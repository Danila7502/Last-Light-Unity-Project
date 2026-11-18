using UnityEngine;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public TextMeshProUGUI inventoryText;

    void Update()
    {
        if (Inventory.Instance == null) return;

        string content = "Инвентарь:\n";
        foreach (var item in Inventory.Instance.items)
            content += $"- {item.itemName}\n";

        inventoryText.text = content;
    }
}