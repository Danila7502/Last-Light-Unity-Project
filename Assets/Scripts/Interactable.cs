using UnityEngine;

public class Interactable : MonoBehaviour
{
    public string itemName = "Предмет";
    public string description = "Описание";
    public Item item;           // ScriptableObject
    public bool isPickup = false;
    public string promptText = "Нажмите E";

    public void OnInteract()
    {
        if (isPickup && item != null)
        {
            Inventory.Instance.AddItem(item);
            Debug.Log($"Подобрано: {item.itemName}");
            Destroy(gameObject);
            return;
        }

        Debug.Log($"Взаимодействие: {itemName} — {description}");
    }
}