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
        
        items.Add(item);
        
        // ВАЖНО: Выводим ТОЧНОЕ значение itemName из объекта Item
        Debug.Log($"[ИНВЕНТАРЬ] Подобран предмет. item.itemName = '{item.itemName}' (длина: {item.itemName?.Length ?? 0} символов)");
        Debug.Log($"[ИНВЕНТАРЬ] Всего предметов в инвентаре: {items.Count}");

        if (item.itemName == "Фонарик")
        {
            // ВАЖНО: Убедись, что itemName записки в Инспекторе написан ТОЧНО так же!
            // Если записка называется "Записка 1" или "Первая записка" — поправь строку ниже.
            bool hasFirstNote = HasItem("Записка у пристани"); 
            
            string thoughtId = hasFirstNote ? "flashlight_with_note" : "flashlight_without_note";
            
            ThoughtsManager.TriggerThought(thoughtId);
        }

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