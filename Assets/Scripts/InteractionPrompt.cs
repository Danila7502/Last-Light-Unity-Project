using UnityEngine;
using TMPro;

public class InteractionPrompt : MonoBehaviour
{
    public TMP_Text promptText;
    public float range = 3f;
    public Camera playerCamera;

    void Update()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            // --- 1. Гвоздь (проверяем ПЕРВЫМ, до DoorController) ---
            Nail nail = hit.collider.GetComponentInParent<Nail>();
            if (nail != null && !nail.isPulled)
            {
                bool hasCrowbar = Inventory.Instance != null &&
                                  Inventory.Instance.HasItem(nail.owner.requiredTool);

                promptText.text = hasCrowbar
                    ? "Удерживайте E — вытащить гвоздь"
                    : "Заколочено. Нужен лом";
                promptText.enabled = true;
                return;
            }

            // --- 2. Обычный предмет ---
            Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
            if (interactable != null)
            {
                promptText.text = interactable.promptText;
                promptText.enabled = true;
                return;
            }

            // --- 3. Дверь ---
            DoorController door = hit.collider.GetComponentInParent<DoorController>();
            if (door != null)
            {
                promptText.text = door.isLocked ? "Заперто" : "Нажмите E";
                promptText.enabled = true;
                return;
            }
        }

        promptText.enabled = false;
    }
}