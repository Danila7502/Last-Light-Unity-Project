using UnityEngine;

public class ArrivalThoughtTrigger : MonoBehaviour
{
    [Header("Настройки")]
    [Tooltip("Через сколько секунд после старта показать мысль")]
    public float delay = 2f;
    
    [Tooltip("ID мысли из ThoughtsManager")]
    public string thoughtId = "arrival_dark";

    private bool triggered = false;

    private void Start()
    {
        Invoke(nameof(Trigger), delay);
    }

    private void Trigger()
    {
        if (triggered) return;
        triggered = true;

        ThoughtsManager.TriggerThought(thoughtId);
    }
}