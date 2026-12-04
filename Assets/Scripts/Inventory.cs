using System;
using System.Collections.Generic;
using System.Linq; // <--- ДОБАВЛЕНО: необходимо для работы .Count(i => ...)
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public static Inventory Instance;
    public List<Item> items = new List<Item>();

    // Событие, которое срабатывает при получении ачивки
    public static event Action<string> OnAchievementUnlocked;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void AddItem(Item item)
    {
        if (item == null) 
        {
            Debug.LogWarning("Попытка добавить null предмет в инвентарь!");
            return;
        }
        
        // Узнаем количество ДО добавления нового предмета
        int currentCount = GetItemCount(item);

        // === ЛОМ ===
        if (item.itemName == "Лом")
        {
            string thoughtId = HasItem("Записка в печи") ? "crowbar_known" : "crowbar_unknown";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        // === ЗАПИСКИ С ЦИФРАМИ (их 3, имя одинаковое) ===
        else if (item.itemName == "Записка с цифрой")
        {
            string thoughtId = (currentCount == 0) ? "number_note_1" : "number_note_2";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        // === ДЕТАЛЬ ОТ ГЕНЕРАТОРА ===
        else if (item.itemName == "Деталь от генератора")
        {
            string thoughtId = HasItem("Записка на тумбе") ? "part_known" : "part_unknown";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        // === ПРОВОДА ДЛЯ ГЕНЕРАТОРА (их 3, имя одинаковое) ===
        else if (item.itemName == "Провода для генератора")
        {
            if (currentCount == 0) ThoughtsManager.TriggerThought("wires_1");
            else if (currentCount == 1) ThoughtsManager.TriggerThought("wires_2");
            else if (currentCount == 2) ThoughtsManager.TriggerThought("wires_3");
        }
        // === КЛЮЧИ ===
        else if (item.itemName == "Ключ от дома")
        {
            ThoughtsManager.TriggerThought("key_house");
        }
        else if (item.itemName == "Ключ от гаража")
        {
            string thoughtId = HasItem("Записка на кресле") ? "key_garage_known" : "key_garage_unknown";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        else if (item.itemName == "Ключ от маяка")
        {
            string thoughtId = HasItem("Записка у люка в маяк") ? "key_lighthouse_known" : "key_lighthouse_unknown";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        // === ДЕТСКИЙ РИСУНОК ===
        else if (item.itemName == "Детский рисунок")
        {
            ThoughtsManager.TriggerThought("child_drawing");
        }
        // === УНИКАЛЬНЫЕ ЗАПИСКИ (Срабатывает только при ПЕРВОМ подборе, currentCount == 0) ===
        else if (!item.isStackable && !string.IsNullOrWhiteSpace(item.noteText))
        {
            switch (item.itemName)
            {
                case "Записка у ящика": if (currentCount == 0) ThoughtsManager.TriggerThought("note_box"); break;
                case "Записка на тумбе": if (currentCount == 0) ThoughtsManager.TriggerThought("note_dresser"); break;
                case "Записка в печи": if (currentCount == 0) ThoughtsManager.TriggerThought("note_stove"); break;
                case "Записка на кресле": if (currentCount == 0) ThoughtsManager.TriggerThought("note_chair"); break;
                case "Записка у люка в маяк": if (currentCount == 0) ThoughtsManager.TriggerThought("note_hatch"); break;
                case "Записка на пульте": if (currentCount == 0) ThoughtsManager.TriggerThought("note_remote"); break;
                case "Записка на столе": if (currentCount == 0) ThoughtsManager.TriggerThought("note_table"); break;
                case "Записка на кровати": if (currentCount == 0) ThoughtsManager.TriggerThought("note_bed"); break;
                case "Записка на 2 этаже": if (currentCount == 0) ThoughtsManager.TriggerThought("note_floor2"); break;
                case "Записка в гараже": if (currentCount == 0) ThoughtsManager.TriggerThought("note_garage"); break;
                case "Записка на холодильнике": if (currentCount == 0) ThoughtsManager.TriggerThought("note_fridge"); break;
                case "Записка на 3 этаже": if (currentCount == 0) ThoughtsManager.TriggerThought("note_floor3"); break;
                case "Записка на пристани": if (currentCount == 0) ThoughtsManager.TriggerThought("note_pier"); break;
                case "Записка на фламинго": if (currentCount == 0) ThoughtsManager.TriggerThought("note_flamingo"); break;
            }
        }

        // === ФОНАРИК (Старая логика) ===
        if (item.itemName == "Фонарик")
        {
            bool hasFirstNote = HasItem("Записка у пристани"); 
            string thoughtId = hasFirstNote ? "flashlight_with_note" : "flashlight_without_note";
            ThoughtsManager.TriggerThought(thoughtId);
        }

        // Теперь добавляем предмет в инвентарь
        items.Add(item);
        
        Debug.Log($"[ИНВЕНТАРЬ] Подобран предмет. item.itemName = '{item.itemName}'");
        CheckForEasterEggs(item.itemName);
    }

    private void CheckForEasterEggs(string itemName)
    {
        int count = items.Count(i => i.itemName == itemName);
        Debug.Log($"[ПАСХАЛКА] Проверка: '{itemName}', текущее количество: {count}");

        // Используем >= 1 для теста, чтобы сработало с первого раза
        if (itemName == "Таблетки от шизофрении" && count >= 5) 
        {
            Debug.Log("[ПАСХАЛКА] ✅ УСЛОВИЕ ВЫПОЛНЕНО! Пытаемся отправить событие...");
            
            if (OnAchievementUnlocked != null)
            {
                OnAchievementUnlocked.Invoke("Поздравляем, вы собрали все таблетки от шизофрении.");
                Debug.Log("[ПАСХАЛКА] ✅ Событие успешно отправлено в UI!");
            }
            else
            {
                Debug.LogError("[ПАСХАЛКА] ❌ ОШИБКА: Список подписчиков события ПУСТ! InventoryUI не подписан или уничтожен.");
            }
        }
        else if (itemName == "Таблетки от биполярки" && count >= 5)
        {
            Debug.Log("[ПАСХАЛКА] ✅ УСЛОВИЕ ВЫПОЛНЕНО! Пытаемся отправить событие...");
            
            if (OnAchievementUnlocked != null)
            {
                OnAchievementUnlocked.Invoke("Поздравляем, вы нашли все таблетки от биполярки.");
                Debug.Log("[ПАСХАЛКА] ✅ Событие успешно отправлено в UI!");
            }
            else
            {
                Debug.LogError("[ПАСХАЛКА] ❌ ОШИБКА: Список подписчиков события ПУСТ!");
            }
        }
    }

    public bool HasItem(string itemName)
    {
        return items.Exists(i => i.itemName == itemName);
    }

    /// <summary>
    /// Возвращает количество предметов с таким же именем (для стакаемых предметов)
    /// </summary>
    public int GetItemCount(Item item)
    {
        if (item == null) return 0;
        return items.Count(i => i.itemName == item.itemName);
    }

    /// <summary>
    /// Удаляет указанное количество предметов из инвентаря
    /// </summary>
    public void RemoveItems(Item item, int count)
    {
        if (item == null) return;
        int removed = 0;
        for (int i = items.Count - 1; i >= 0 && removed < count; i--)
        {
            if (items[i] != null && items[i].itemName == item.itemName)
            {
                items.RemoveAt(i);
                removed++;
            }
        }
    }
}