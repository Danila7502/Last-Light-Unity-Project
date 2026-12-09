using UnityEngine;

public class ThoughtTrigger : MonoBehaviour
{
    [Header("Настройки")]
    [Tooltip("ID мысли из ThoughtsManager")]
    public string thoughtId = "";
    
    [Tooltip("Показать текст только один раз (при первом взаимодействии)")]
    public bool showOnce = true;

    private bool hasBeenTriggered = false;

    /// <summary>
    /// Вызывается при нажатии E на объекте
    /// </summary>
    public void OnInteract()
    {
        if (string.IsNullOrEmpty(thoughtId))
        {
            Debug.LogWarning("ThoughtTrigger: Не указан thoughtId!", this);
            return;
        }

        if (showOnce && hasBeenTriggered)
            return;

        ThoughtsManager.TriggerThought(thoughtId);
        hasBeenTriggered = true;
    }

    /// <summary>
    /// Текст подсказки при наведении
    /// </summary>
    public string GetPrompt()
    {
        return "E";
    }
}