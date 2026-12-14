using UnityEngine;

public class VHSTape : MonoBehaviour
{
    [Header("Ссылки")]
    public TVVideoPlayer targetTV;

    // Этот метод будет вызываться при нажатии E
    public void OnInteract()
    {
        if (targetTV != null)
        {
            targetTV.TryPlayVideo();
        }
    }

    // Текст, который увидит игрок при наведении
    public string GetPrompt()
    {
        // Не показываем подсказку, если идёт блэкаут
        if (DoorController.isBlackoutActive) return "";
        
        // Не показываем подсказку, если нет электричества
        if (targetTV == null || targetTV.generatorRepair == null || !targetTV.generatorRepair.HasPower)
            return "";
        
        return "E";
    }
}