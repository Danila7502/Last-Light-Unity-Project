using UnityEngine;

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
        if (isLocked)
        {
            // === НОВОЕ: Проверка на сюжетную блокировку ===
            if (isNarrativeLocked && !hasShownNarrativeLockThought)
            {
                hasShownNarrativeLockThought = true; // Больше этот текст не покажется
                ThoughtsManager.TriggerThought("door_locked_narrative");
                
                // Проигрываем звук запертой двери (опционально, для атмосферы)
                if (audioSource != null && lockedSound != null)
                    audioSource.PlayOneShot(lockedSound);
                return;
            }
            // ==============================================

            // Обычная логика ключа (не сработает, т.к. requiredKey = "")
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
}