using UnityEngine;

[RequireComponent(typeof(AudioSource))] // Гарантируем наличие компонента звука
public class Interactable : MonoBehaviour
{
    public string itemName = "Предмет";
    public string description = "Описание";
    public Item item;           // ScriptableObject
    public bool isPickup = false;
    public string promptText = "Нажмите E";

    [Header("Звук подбора")]
    public AudioClip pickupSound; // Перетащи сюда звук подбора
    private AudioSource audioSource;

    void Awake()
    {
        // Получаем или добавляем AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        // Базовые настройки, чтобы звук не играл сам по себе при появлении
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // 3D-звук (чтобы было слышно, откуда взяли предмет)
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;
    }

    public virtual string GetPrompt() => item != null && !string.IsNullOrWhiteSpace(item.noteText)
        ? "Нажмите E — прочитать записку" : promptText;

    public virtual void OnInteract()
    {
        if (isPickup && item != null)
        {
            if (Inventory.Instance == null) return;

            // 1. Сначала проигрываем звук
            if (pickupSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(pickupSound);
            }

            // 2. Добавляем в инвентарь и показываем UI
            Inventory.Instance.AddItem(item);
            InventoryUI.Read(item); // Убедись, что этот метод существует в твоем InventoryUI
            Debug.Log($"Подобрано: {item.itemName}");

            // 3. Уничтожаем объект с небольшой задержкой, чтобы звук успел проиграться
            // Если звук короче 0.1 сек, ставим минимальную задержку 0.1 сек
            float destroyDelay = pickupSound != null ? pickupSound.length : 0.1f;
            Destroy(gameObject, Mathf.Clamp(destroyDelay, 0.1f, 0.5f));

            return;
        }

        // Если это не подбор, а просто взаимодействие (например, кнопка или рычаг)
        Debug.Log($"Взаимодействие: {itemName} — {description}");
    }
}