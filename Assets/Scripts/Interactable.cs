using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Interactable : MonoBehaviour
{
    public string itemName = "Предмет";
    public string description = "Описание";
    public Item item;           
    public bool isPickup = false;
    [SerializeField] private bool uniquePickup;
    public string promptText = "Нажмите E";

    [Header("Звук подбора")]
    public AudioClip pickupSound; 
    private AudioSource audioSource;
    
    // НОВАЯ ПЕРЕМЕННАЯ: защищает от повторного подбора
    private bool hasBeenPickedUp = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; 
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;
    }

    private bool AlreadyInInventory => uniquePickup && item != null && Inventory.Instance != null &&
        Inventory.Instance.HasItem(item.itemName);

    internal bool IsAvailablePickup => isActiveAndEnabled && isPickup && item != null &&
        !hasBeenPickedUp && !AlreadyInInventory && enabled; // <-- ДОБАВЛЕНО: && enabled

    public virtual string GetPrompt()
    {
        // === НОВОЕ: Не показываем подсказку, если компонент отключён ===
        if (!enabled)
            return "";
        // ================================================================

        if (AlreadyInInventory)
            return $"{item.itemName} уже в инвентаре";
        return item != null && !string.IsNullOrWhiteSpace(item.noteText)
            ? "Нажмите E — прочитать записку" : promptText;
    }

    public bool reusablePickup;
    public void RestorePickup()
    {
        hasBeenPickedUp = false;
        gameObject.SetActive(true);
    }

    public virtual void OnInteract()
    {
        // === НОВАЯ ПРОВЕРКА: Если компонент отключён, ничего не делаем ===
        if (!enabled)
        {
            Debug.Log($"[Interactable] {itemName} отключён — подбор заблокирован");
            return;
        }
        // ================================================================

        // 1. МГНОВЕННАЯ БЛОКИРОВКА: если уже подбираем, выходим из метода
        if (hasBeenPickedUp || AlreadyInInventory) return;

        if (isPickup && item != null)
        {
            if (Inventory.Instance == null) 
            {
                Debug.LogError("Inventory.Instance равен null!");
                return;
            }

            // Блокируем СРАЗУ ЖЕ, до проигрывания звука и добавления в инвентарь
            hasBeenPickedUp = true; 

            // 2. Проигрываем звук
            if (!reusablePickup && pickupSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(pickupSound);
            }

            // 3. Добавляем в инвентарь
            Inventory.Instance.AddItem(item);
            
            // 4. Показываем UI (если это записка) и передаем ID мысли для отложенного показа
            if (!string.IsNullOrWhiteSpace(item.noteText))
            {
                string thoughtId = Inventory.Instance.GetNoteCloseThoughtId(item);
                InventoryUI.Read(item, false, thoughtId); 
            }
            
            Debug.Log($"Подобрано: {item.itemName}");

            // 5. Уничтожаем объект с задержкой для звука
            float destroyDelay = pickupSound != null ? pickupSound.length : 0.1f;
            if (reusablePickup)
            {
                if (pickupSound) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
                gameObject.SetActive(false);
            }
            else Destroy(gameObject, Mathf.Clamp(destroyDelay, 0.1f, 0.5f));

            return;
        }

        // Если это не подбор, а просто взаимодействие
        Debug.Log($"Взаимодействие: {itemName} — {description}");
        gameObject.SetActive(false); 
    }
}
