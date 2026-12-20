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

        // === ИЗОЛЕНТА ===
        if (item.itemName == "Изолента")
        {
            string thoughtId = (currentCount == 0) ? "tape_first" : "tape_duplicate";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        // === ОТВЁРТКА ===
        else if (item.itemName == "Отвертка" || item.itemName == "Отвёртка") // Проверка на случай буквы 'ё'
        {
            string thoughtId = (currentCount == 0) ? "screwdriver_first" : "screwdriver_duplicate";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        // === ЛОМ ===
        else if (item.itemName == "Молот")
        {
            ThoughtsManager.TriggerThought("hammer_found");
        }
        else if (item.itemName == "Лом")
        {
            string thoughtId = HasItem("Записка в печи") ? "crowbar_known" : "crowbar_unknown";
            ThoughtsManager.TriggerThought(thoughtId);
        }
        // === ЗАПИСКИ С ЦИФРАМИ (их 3, имя одинаковое) ===
        else if (item.itemName == "Записка с цифрой")
        {
            string thoughtId;
            if (currentCount == 0) thoughtId = "number_note_1";
            else if (currentCount == 1) thoughtId = "number_note_2";
            else thoughtId = "number_note_3"; // <-- ДОБАВЛЕНО: третья записка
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

    /// <summary>
    /// Возвращает ID мысли, которая должна сработать ПОСЛЕ закрытия окна чтения этой записки.
    /// </summary>
    public string GetNoteCloseThoughtId(Item item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.noteText)) return null;

        // Количество УЖЕ в инвентаре (так как этот метод вызывается после AddItem)
        int count = GetItemCount(item); 

        if (item.itemName == "Записка с цифрой")
        {
            if (count == 1) return "number_note_1";
            if (count == 2) return "number_note_2";
            if (count == 3) return "number_note_3";
        }

        switch (item.itemName)
        {
            case "Записка у пристани": return "first_note_david";
            case "Записка у ящика": return "note_box";
            case "Записка на тумбе": return "note_dresser";
            case "Записка в печи": return "note_stove";
            case "Записка на кресле": return "note_chair";
            case "Записка у люка в маяк": return "note_hatch";
            case "Записка на пульте": return "note_remote";
            case "Записка на столе": return "note_table";
            case "Записка на кровати": return "note_bed";
            case "Записка на 2 этаже": return "note_floor2";
            case "Записка в гараже": return "note_garage";
            case "Записка на холодильнике": return "note_fridge";
            case "Записка на 3 этаже": return "note_floor3";
            case "Записка на пристани": return "note_pier";
            case "Записка на фламинго": return "note_flamingo";
        }

        return null;
    }
}
