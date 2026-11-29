using UnityEngine;
using TMPro;

public class InteractionPrompt : MonoBehaviour
{
    public TMP_Text promptText;
    public float range = 3f;
    public Camera playerCamera;

    void Update()
    {
        // --- ДОБАВИТЬ ЭТУ СТРОКУ ---
        if (KeypadController.IsPanelOpen)
        {
            promptText.enabled = false;
            return;
        }
        // ---------------------------

        if (InventoryUI.IsModal)
        {
            promptText.enabled = false;
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (GeneratorWires.RaycastInteraction(ray, range, out RaycastHit hit))
        {
            // --- 1. Гвоздь (проверяем ПЕРВЫМ) ---
            Nail nail = hit.collider.GetComponentInParent<Nail>();
            if (nail != null && !nail.isPulled)
            {
                BoardedDoor boardedDoor = nail.GetComponentInParent<BoardedDoor>();
                CrowbarManager crowbar = FindFirstObjectByType<CrowbarManager>(); // Исправлено предупреждение
                
                bool hasCrowbarInHand = crowbar != null && crowbar.IsEquipped;
                bool hasCrowbarInInv = Inventory.Instance != null && Inventory.Instance.HasItem(boardedDoor.requiredTool);

                if (!hasCrowbarInInv)
                {
                    promptText.text = "Заколочено. Нужен лом";
                }
                else if (!hasCrowbarInHand)
                {
                    promptText.text = "Нужно взять лом в руку (J)";
                }
                else
                {
                    promptText.text = "Удерживайте E — вытащить гвоздь";
                }
                
                promptText.enabled = true;
                return;
            }

                        GeneratorWires wires = hit.collider.GetComponentInParent<GeneratorWires>();
            if (wires != null)
            {
                if (wires.IsComplete)
                {
                    promptText.text = "Провода подключены";
                }
                else if (!wires.HasWires && !wires.HasTape)
                {
                    promptText.text = "Нужны провода и изолента";
                }
                else if (!wires.HasTape)
                {
                    promptText.text = "Нужна изолента";
                }
                else
                {
                    promptText.text = "Нажмите E — чинить щиток";
                }
                
                promptText.enabled = !wires.IsOpen;
                return;
            }

            // --- Проверка на Кодовый Замок ---
            if (KeypadController.IsPanelOpen)
            {
                promptText.enabled = false;
                return;
            }

            KeypadController keypad = hit.collider.GetComponentInParent<KeypadController>();
            if (keypad != null)
            {
                if (keypad.linkedLid != null && keypad.linkedLid.isUnlocked)
                    promptText.text = "Ящик открыт";
                else
                    promptText.text = "Нажмите E — ввести код";

                promptText.enabled = true;
                return;
            }

            // --- Проверка на Ящик (текст "Неверный код") ---
            CrateLid crateLid = hit.collider.GetComponentInParent<CrateLid>();
            if (crateLid != null)
            {
                if (crateLid.isUnlocked)
                    promptText.text = "Ящик открыт";
                else
                    promptText.text = "Неверный код";

                promptText.enabled = true;
                return;
            }

            // --- 2. Обычный предмет ---
            Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
            if (interactable != null)
            {
                promptText.text = interactable.GetPrompt();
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
