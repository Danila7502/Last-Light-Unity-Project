using UnityEngine;
using TMPro;

public class InteractionPrompt : MonoBehaviour
{
    public TMP_Text promptText;
    public float range = 3f;
    public Camera playerCamera;
    private CrowbarManager crowbar;
    private HammerManager hammer;
    private PlayerInteraction interaction;

    private void Start()
    {
        crowbar = playerCamera.GetComponentInParent<CrowbarManager>();
        hammer = playerCamera.GetComponentInParent<HammerManager>();
        interaction = playerCamera.GetComponentInParent<PlayerInteraction>();
    }

    void Update()
    {
        if (KeypadController.IsPanelOpen || InventoryUI.IsModal)
        {
            promptText.enabled = false;
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (PlayerInteraction.RaycastTarget(ray, range, out RaycastHit hit))
        {
            // --- 1. Гвоздь (проверяем ПЕРВЫМ) ---
            Nail nail = hit.collider.GetComponentInParent<Nail>();
            if (nail != null && !nail.isPulled && nail.owner != null)
            {
                if (!nail.owner.HasRequiredTool)
                {
                    promptText.text = "Заколочено. Нужен лом";
                }
                else if (!nail.owner.CanPullNail(nail, crowbar))
                {
                    promptText.text = "Нужно взять лом в руку (J)";
                }
                else
                {
                    float progress = interaction != null ? interaction.GetPryProgress(nail) : 0f;
                    promptText.text = progress > 0f ? "Выдёргиваем гвоздь…"
                        : "Удерживайте E — вытащить гвоздь";
                }
                
                promptText.enabled = true;
                return;
            }

            GeneratorWires wires = hit.collider.GetComponentInParent<GeneratorWires>();
            if (wires != null)
            {
                promptText.text = wires.GetPrompt();
                promptText.enabled = !wires.IsOpen;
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
            DoorController door = hit.collider.GetComponentInParent<DoorController>();
            if (door && door.TryGetComponent(out ExitLockPuzzle exit) && exit.Prompt.Length > 0)
            {
                promptText.text = exit.Prompt;
                promptText.enabled = true;
                return;
            }
            if (door && door.SealedForManualDrive)
            {
                promptText.text = "Заперто";
                promptText.enabled = true;
                return;
            }
            if (door && door.isLighthouseDoor && !door.isLocked)
            {
                promptText.text = "Нажмите E";
                promptText.enabled = true;
                return;
            }
            if (door && door.CanBreach && hammer && hammer.FireLit && !hammer.HasHammer)
            {
                promptText.text = "Нужен молот";
                promptText.enabled = true;
                return;
            }
            if (door && door.CanBreach && hammer && hammer.HasHammer)
            {
                promptText.text = hammer.Equipped ? "" : hammer.Prompt;
                promptText.enabled = !hammer.Equipped;
                return;
            }
            Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
            if (interactable != null)
            {
                promptText.text = interactable.GetPrompt();
                promptText.enabled = !string.IsNullOrEmpty(promptText.text);
                return;
            }

            // --- 3. Дверь ---
            if (door != null)
            {
                promptText.text = door.isLocked ? "Заперто" : "Нажмите E";
                promptText.enabled = true;
                return;
            }

            // --- Проверка на Видеокассету ---
            VHSTape vhsTape = hit.collider.GetComponentInParent<VHSTape>();
            if (vhsTape != null)
            {
                promptText.text = vhsTape.GetPrompt();
                promptText.enabled = true;
                return;
            }

            // --- Проверка на Гитару ---
            Guitar guitar = hit.collider.GetComponentInParent<Guitar>();
            if (guitar != null)
            {
                promptText.text = guitar.GetPrompt();
                promptText.enabled = true;
                return;
            }

            // --- Проверка на SoundInteractable ---
            SoundInteractable soundObj = hit.collider.GetComponentInParent<SoundInteractable>();
            if (soundObj != null)
            {
                promptText.text = soundObj.GetPrompt();
                promptText.enabled = true;
                return;
            }

            // --- Проверка на Печь ---
            StoveFireManager stove = hit.collider.GetComponentInParent<StoveFireManager>();
            if (stove != null)
            {
                string prompt = stove.GetPrompt();
                if (!string.IsNullOrEmpty(prompt))
                {
                    promptText.text = prompt;
                    promptText.enabled = true;
                    return;
                }
            }
        }

        promptText.enabled = false;
    }
}
