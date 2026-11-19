using UnityEngine;

public class DoorController : MonoBehaviour
{
    [Header("Settings")]
    public float openAngle = 90f;
    public float openSpeed = 2f;
    public bool isLocked = false;
    [Tooltip("Точное имя предмета в инвентаре. Пусто = ключ не нужен")]
    public string requiredKey = "";
    [Tooltip("Забрать ключ из инвентаря после открытия")]
    public bool consumeKey = false;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip openSound;
    public AudioClip lockedSound;
    public AudioClip unlockSound;

    public bool IsOpen => isOpen;

    private bool isOpen = false;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isAnimating = false;

    void Start()
    {
        closedRotation = transform.rotation;
        openRotation = Quaternion.Euler(transform.eulerAngles + new Vector3(0, openAngle, 0));
    }

    public void Interact()
    {
        // Если заперто — проверяем ключ
        if (isLocked)
        {
            if (!string.IsNullOrEmpty(requiredKey) &&
                Inventory.Instance != null &&
                Inventory.Instance.HasItem(requiredKey))
            {
                // Ключ есть — разблокируем
                isLocked = false;
                if (audioSource != null && unlockSound != null)
                    audioSource.PlayOneShot(unlockSound);
                Debug.Log($"Дверь открыта ключом: {requiredKey}");
                // consumeKey пока не реализуем — ключи в игре многоразовые по сюжету
            }
            else
            {
                if (audioSource != null && lockedSound != null)
                    audioSource.PlayOneShot(lockedSound);
                Debug.Log(isLocked ? "Дверь заперта. Нужен ключ." : "");
                return;
            }
        }

        if (isAnimating) return;

        isOpen = !isOpen;
        StartCoroutine(RotateDoor(isOpen ? openRotation : closedRotation));

        if (audioSource != null && openSound != null)
            audioSource.PlayOneShot(openSound);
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
}