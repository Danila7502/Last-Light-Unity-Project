using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class Item : ScriptableObject
{
    public string itemName = "Предмет";
    [TextArea] public string description = "Описание";
    public Sprite icon;
}