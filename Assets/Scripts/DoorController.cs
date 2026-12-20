using UnityEngine;
using System.Collections; // <-- ДОБАВЛЕНО: необходимо для IEnumerator и WaitForSeconds

public class DoorController : MonoBehaviour
{
    [Header("Settings")]
    public float openAngle = 90f;
    public float openSpeed = 2f;
    public bool isLocked = false;
    [Tooltip("Ключ для открытия в инвентаре. Пусто = дверь не заперта")]
    public string requiredKey = "";
    [Tooltip("Тратится ли ключ при открытии двери")]
    public bool consumeKey = false;

    [Header("Thought (опционально)")]
    [Tooltip("ID мысли из ThoughtsManager. Оставь пустым, если мысль не нужна.")]
    public string thoughtId = "";
    [Tooltip("Через сколько секунд после открытия показать мысль")]
    public float thoughtDelay = 1f;

    [Header("Сюжетная блокировка")]
    [Tooltip("Была ли дверь заблокирована скриптом маяка")]
    private bool isNarrativeLocked = false;
    
    [Tooltip("Показывали ли мы уже мысль о закрытой двери")]
    private bool hasShownNarrativeLockThought = false;

    [Header("Сюжетные триггеры (Блэкаут)")]
    [Tooltip("Дверь к лампе маяка, которая захлопнется при попытке открыть эту дверь")]
    public DoorController lighthouseDoorToLock;
    
    [Tooltip("Сработал ли уже триггер выключения света")]
    private bool hasTriggeredBlackout = false;

    [Tooltip("Является ли эта дверь дверью маяка (для правильного текста)")]
    public bool isLighthouseDoor = false;

    [Tooltip("Объект луча маяка (чтобы выключить его при блэкауте)")]
    public LighthouseBeam lighthouseBeam;

    [Tooltip("Фонарик игрока (чтобы сломать его при блэкауте)")]
    public FlashlightManager playerFlashlight;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip openSound;      // Скрип петель / толчок двери
    public AudioClip lockedSound;    // Звук "дверь заперта" (глухой стук)
    public AudioClip unlockSound;    // Звук поворота ключа / отпирания

    public bool IsOpen => isOpen;

    private bool isOpen = false;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isAnimating = false;

    public static bool isBlackoutActive = false;
    void Awake()
    {
        if (lighthouseDoorToLock) isBlackoutActive = false;
    }
    void Start()
    {
        closedRotation = transform.rotation;
        openRotation = Quaternion.Euler(transform.eulerAngles + new Vector3(0, openAngle, 0));
        
        // Гарантируем, что звук двери является 3D (слышно, откуда он идет)
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.spatialBlend = 1f; // 1 = полный 3D звук
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;
    }

    bool awaitingLampEntry;
    internal bool EnteredAfterBreach => isLighthouseDoor && !isLocked && !awaitingLampEntry;
    bool leavingLampRoom;
    public bool ExitUnlocked { get; private set; }
    public bool SealedForManualDrive { get; private set; }
    [SerializeField] AudioClip lockLandingSound;
    public bool CanBreach => isLighthouseDoor && isNarrativeLocked && isLocked && !isAnimating;
    MeshRenderer lockMesh;

    public bool AimingAtLock(Ray ray)
    {
        if (!CanBreach) return false;
        if (!lockMesh)
        {
            var meshes = GetComponentsInChildren<MeshRenderer>();
            foreach (var mesh in meshes)
                if (mesh.name == "Цилиндр" || mesh.name == "Cylinder") lockMesh = mesh;
            // The imported door consists of one panel and one small lock.
            if (!lockMesh && meshes.Length == 2)
                foreach (var mesh in meshes)
                    if (mesh.bounds.size.magnitude < .3f) lockMesh = mesh;
        }
        if (!lockMesh) return false;
        var space = lockMesh.transform.worldToLocalMatrix;
        return lockMesh.localBounds.IntersectRay(new Ray(space.MultiplyPoint3x4(ray.origin),
            space.MultiplyVector(ray.direction)));
    }

    public void HammerImpact(AudioClip impact, bool final)
    {
        if (!CanBreach) return;
        var sound = impact ? impact : lockedSound;
        if (sound) audioSource.PlayOneShot(sound);
        if (!final || !lockMesh) return;
        awaitingLampEntry = true;
        FindFirstObjectByType<LighthouseLeverPuzzle>()?.PrepareRestart(this);
        isNarrativeLocked = false;
        isLocked = false;
        var part = Instantiate(lockMesh.transform, lockMesh.transform.parent);
        fallenLock = part.gameObject;
        lockMesh.gameObject.SetActive(false);
        var panels = GetComponentsInChildren<Collider>();
        part.SetParent(null, true);
        var box = part.gameObject.AddComponent<BoxCollider>();
        box.center = lockMesh.localBounds.center;
        box.size = lockMesh.localBounds.size;
        foreach (var panel in panels)
            if (!panel.transform.IsChildOf(part)) Physics.IgnoreCollision(box, panel);
        var body = part.gameObject.AddComponent<Rigidbody>();
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.angularVelocity = transform.right * 3;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        part.gameObject.AddComponent<FallingLock>().Begin(body, lockLandingSound);

    }

    GameObject fallenLock;

    public void EndManualDrive(bool won)
    {
        leavingLampRoom = won;
        audioSource.Stop();
        SealedForManualDrive = false;
        isLocked = isNarrativeLocked = !won;
        if (fallenLock) Destroy(fallenLock);
        if (!won && lockMesh) lockMesh.gameObject.SetActive(true);
    }

    public void SealForManualDrive()
    {
        StopAllCoroutines();
        CancelInvoke(nameof(TriggerDoorThought));
        audioSource.Stop();
        SealedForManualDrive = true;
        isOpen = false;
        isLocked = true;
        isAnimating = false;
        transform.rotation = closedRotation;
    }

    public void Interact()
    {
        if (SealedForManualDrive) return;
        if (isLocked && TryGetComponent(out ExitLockPuzzle puzzle) && puzzle.TryUse()) return;
        // === ТРИГГЕР БЛЭКАУТА (срабатывает только для двери дома) ===
        if (lighthouseDoorToLock != null && isNarrativeLocked && !hasTriggeredBlackout)
        {
            hasTriggeredBlackout = true;
            
            isBlackoutActive = true;
            FindFirstObjectByType<WindowHaunting>()?.Begin();
            // 1. Бесшумно закрываем и блокируем дверь маяка
            lighthouseDoorToLock.SilentLockAndClose();
            
            // 2. Полностью выключаем ВЕСЬ свет в сцене
            LampController[] allLamps = FindObjectsByType<LampController>(FindObjectsSortMode.None);
            foreach (LampController lamp in allLamps)
            {
                if (lamp != null) lamp.SetPower(false);
            }

            // 3. Выключаем луч маяка
            if (lighthouseBeam != null)
            {
                lighthouseBeam.SetLit(false);
            }

            // 4. Выключаем телевизор
            foreach (var tv in FindObjectsByType<TVVideoPlayer>(FindObjectsSortMode.None))
                tv.PowerOff();
            foreach (var effects in FindObjectsByType<GeneratorPowerEffects>(FindObjectsSortMode.None))
                effects.TurnOffTV();

            // 5. "Ломаем" фонарик игрока
            if (playerFlashlight != null) playerFlashlight.SetBroken(true);
        }
        // ==========================================================

        if (isLocked)
        {
            // === Проверка на сюжетную блокировку ===
            if (isNarrativeLocked && !hasShownNarrativeLockThought)
            {
                hasShownNarrativeLockThought = true; 
                
                // Выбираем текст в зависимости от того, какая это дверь
                if (isLighthouseDoor)
                {
                    ThoughtsManager.TriggerThought("door_lighthouse_locked");
                    StartCoroutine(TriggerStoveThoughtAfterDelay(10f));
                }
                else
                {
                    ThoughtsManager.TriggerThought(hasTriggeredBlackout ? "return_to_lamp" : "door_locked_narrative");
                }
                
                if (audioSource != null && lockedSound != null)
                    audioSource.PlayOneShot(lockedSound);
                return;
            }
            // ==============================================

            // Обычная логика ключа
            if (!string.IsNullOrEmpty(requiredKey) &&
                Inventory.Instance != null &&
                Inventory.Instance.HasItem(requiredKey))
            {
                isLocked = false;
                if (audioSource != null && unlockSound != null)
                    audioSource.PlayOneShot(unlockSound);
            }
            else
            {
                if (audioSource != null && lockedSound != null)
                    audioSource.PlayOneShot(lockedSound);
                return;
            }
        }

        if (isAnimating) return;

        isOpen = !isOpen;
        StartCoroutine(RotateDoor(isOpen ? openRotation : closedRotation));

        if (audioSource != null && openSound != null)
        {
            audioSource.PlayOneShot(openSound);
        }
        
        if (isOpen && leavingLampRoom)
        {
            leavingLampRoom = false;
            ThoughtsManager.TriggerThought("exit_house");
        }
        else if (isOpen && awaitingLampEntry)
        {
            awaitingLampEntry = false;
            ThoughtsManager.TriggerThought("lamp_restart");
        }
        else if (isOpen && !ExitUnlocked && !string.IsNullOrEmpty(thoughtId) && !(isLighthouseDoor && hasShownNarrativeLockThought))
        {
            Invoke(nameof(TriggerDoorThought), thoughtDelay);
        }
    }

    public void OpenExit()
    {
        ExitUnlocked = true;
        isNarrativeLocked = isLocked = false;
        if (!isOpen) Interact();
        ThoughtsManager.TriggerThought("find_david");
        FindFirstObjectByType<EndingSequence>()?.Reveal();
    }

    public void CloseSmoothly(float duration)
    {
        if (!isOpen && !isAnimating) return;
        StopAllCoroutines();
        isOpen = false;
        if (audioSource && openSound) audioSource.PlayOneShot(openSound);
        StartCoroutine(EaseClosed(duration));
    }

    System.Collections.IEnumerator EaseClosed(float duration)
    {
        isAnimating = true;
        Quaternion from = transform.rotation;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            transform.rotation = Quaternion.Slerp(from, closedRotation, Mathf.SmoothStep(0, 1, t / duration));
            yield return null;
        }
        transform.rotation = closedRotation;
        isAnimating = false;
    }

    System.Collections.IEnumerator RotateDoor(Quaternion target)
    {
        isAnimating = true;
        while (Quaternion.Angle(transform.rotation, target) > 0.1f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, target, openSpeed * Time.deltaTime);
            yield return null;
        }
        transform.rotation = target;
        isAnimating = false;
    }

    public void Unlock()
    {
        if (SealedForManualDrive) return;
        isLocked = false;
    }

    /// <summary>
    /// Бесшумно закрывает дверь и блокирует её навсегда (ключи больше не работают).
    /// </summary>
    public void SilentLockAndClose()
    {
        isLocked = true;
        requiredKey = ""; // Очищаем требование ключа
        isNarrativeLocked = true; // <-- НОВОЕ: помечаем как сюжетную блокировку
        
        if (isOpen)
        {
            isOpen = false;
            StartCoroutine(RotateDoor(closedRotation));
        }
    }

    private void TriggerDoorThought()
    {
        if (!string.IsNullOrEmpty(thoughtId))
        {
            ThoughtsManager.TriggerThought(thoughtId);
        }
    }

    private IEnumerator TriggerStoveThoughtAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ThoughtsManager.TriggerThought("stove_thought");
        
        // Активируем последовательность с печью (разблокирует предметы и взаимодействие)
        StoveFireManager.ActivateSequence();
        FindFirstObjectByType<WindowHaunting>()?.Intensify();
        
        StoveFireManager stoveManager = FindFirstObjectByType<StoveFireManager>();
        if (stoveManager != null)
        {
            stoveManager.EnablePickupItems();
        }
    }
}
