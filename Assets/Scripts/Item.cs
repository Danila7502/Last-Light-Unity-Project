using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class Item : ScriptableObject
{
    public string itemName = "Предмет";
    [TextArea] public string description = "Описание";
    public Sprite icon;
    [TextArea(3, 10)] public string noteText;
    public AudioClip noteVoice;
    
    [Header("Стаки")]
    [Tooltip("Если true, одинаковые предметы группируются (x2, x3...)")]
    public bool isStackable = false;
}
