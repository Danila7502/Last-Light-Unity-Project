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

    public void Interact()
    {
        // === ТРИГГЕР БЛЭКАУТА (срабатывает только для двери дома) ===
        if (lighthouseDoorToLock != null && isNarrativeLocked && !hasTriggeredBlackout)
        {
            hasTriggeredBlackout = true;
            
            isBlackoutActive = true;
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
            GeneratorPowerEffects tvEffects = FindFirstObjectByType<GeneratorPowerEffects>();
            if (tvEffects != null) tvEffects.TurnOffTV();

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
                    ThoughtsManager.TriggerThought("door_locked_narrative");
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
        
        if (isOpen && !string.IsNullOrEmpty(thoughtId))
        {
            Invoke(nameof(TriggerDoorThought), thoughtDelay);
        }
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
        
        StoveFireManager stoveManager = FindFirstObjectByType<StoveFireManager>();
        if (stoveManager != null)
        {
            stoveManager.EnablePickupItems();
        }
    }
}