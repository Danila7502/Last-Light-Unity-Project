using UnityEngine;

public class Interactable : MonoBehaviour
{
    public string itemName = "�������";
    public string description = "��������";
    public Item item;           // ScriptableObject
    public bool isPickup = false;
    public string promptText = "������� E";

    public virtual string GetPrompt() => item != null && !string.IsNullOrWhiteSpace(item.noteText)
        ? "Нажмите E — прочитать записку" : promptText;

    public virtual void OnInteract()
    {
        if (isPickup && item != null)
        {
            if (Inventory.Instance == null) return;
            Inventory.Instance.AddItem(item);
            InventoryUI.Read(item);
            Debug.Log($"���������: {item.itemName}");
            Destroy(gameObject);
            return;
        }

        Debug.Log($"��������������: {itemName} � {description}");
    }
}