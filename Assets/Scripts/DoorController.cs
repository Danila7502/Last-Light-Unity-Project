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
            if (!string.IsNullOrEmpty(requiredKey) &&
                Inventory.Instance != null &&
                Inventory.Instance.HasItem(requiredKey))
            {
                isLocked = false;
                if (audioSource != null && unlockSound != null)
                    audioSource.PlayOneShot(unlockSound);
                
                if (consumeKey)
                {
                    // Тут можно добавить логику удаления ключа из инвентаря, если нужно
                    Debug.Log($"Ключ использован: {requiredKey}");
                }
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
            // Небольшая задержка, чтобы звук открывания совпал с началом движения
            audioSource.PlayOneShot(openSound);
        }
        // === НОВОЕ: Показываем мысль с задержкой (только если дверь открывается, а не закрывается) ===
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

    private void TriggerDoorThought()
    {
        if (!string.IsNullOrEmpty(thoughtId))
        {
            ThoughtsManager.TriggerThought(thoughtId);
        }
    }
}