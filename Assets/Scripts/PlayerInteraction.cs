using UnityEngine;
using UnityEngine.UI;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Ray")]
    public float range = 3f;
    public Camera playerCamera;

    [Header("Nail Hold")]
    public float nailHoldTime = 2f;
    public Image holdProgressImage;   // �����������

    private Nail currentNail;
    private float holdTimer = 0f;
    private bool holding = false;

    private GeneratorWires activeWires;
    private CrowbarManager crowbar;

    private void Awake() => crowbar = GetComponent<CrowbarManager>();

    public float GetPryProgress(Nail nail) => holding && currentNail == nail && nailHoldTime > 0f
        ? Mathf.Clamp01(holdTimer / nailHoldTime) : 0f;

    public static bool RaycastTarget(Ray ray, float range, out RaycastHit hit)
    {
        if (!GeneratorWires.RaycastInteraction(ray, range, out hit))
            return false;

        // A plank or the door can sit slightly in front of a nail's collider.
        if (hit.collider.GetComponentInParent<Nail>() == null &&
            hit.collider.GetComponentInParent<BoardedDoor>() is BoardedDoor door &&
            door.TryGetNailHit(ray, Mathf.Min(range, hit.distance + 0.18f), out RaycastHit nailHit))
        {
            hit = nailHit;
        }
        return true;
    }

    void Update()
    {
        if (InventoryUI.IsModal || KeypadController.IsPanelOpen || (activeWires != null && activeWires.IsOpen))
        {
            if (holding) ResetHold();
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool hasHit = RaycastTarget(ray, range, out RaycastHit hit);

        Nail nailHit = hasHit ? hit.collider.GetComponentInParent<Nail>() : null;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (nailHit != null)
            {
                if (nailHit.owner != null && nailHit.owner.CanPullNail(nailHit, crowbar))
                {
                    currentNail = nailHit;
                    holdTimer = 0f;
                    holding = true;
                    crowbar.StartPrying();
                    currentNail.PlayPryingSound();
                }
            }
            else if (hasHit)
            {
                HandleInstantInteraction(hit);
            }
        }

        if (!holding)
        {
            if (holdProgressImage != null)
                holdProgressImage.gameObject.SetActive(false);
            return;
        }

        if (!Input.GetKey(KeyCode.E) || currentNail == null || nailHit != currentNail ||
            currentNail.owner == null || !currentNail.owner.CanPullNail(currentNail, crowbar))
        {
            ResetHold();
            return;
        }

        holdTimer += Time.deltaTime;
        if (holdProgressImage != null)
        {
            holdProgressImage.gameObject.SetActive(true);
            holdProgressImage.fillAmount = holdTimer / nailHoldTime;
        }

        if (holdTimer >= nailHoldTime)
        {
            Nail nail = currentNail;
            ResetHold();
            nail.Pull();
        }
    }

    void ResetHold()
    {
        holding = false;
        if (crowbar != null)
        {
            crowbar.StopPrying();
        }
        
        // Останавливаем звук скрежета при отпускании кнопки
        if (currentNail != null)
        {
            currentNail.StopPryingSound();
        }
        currentNail = null;
        holdTimer = 0f;
        if (holdProgressImage != null)
        {
            holdProgressImage.fillAmount = 0f;
            holdProgressImage.gameObject.SetActive(false);
        }
    }

    void HandleInstantInteraction(RaycastHit hit)
    {
        GeneratorWires wires = hit.collider.GetComponentInParent<GeneratorWires>();
        if (wires != null)
        {
            if (wires.TryOpen(GetComponentInParent<PlayerMovement>(), playerCamera))
                activeWires = wires;
            return;
        }

        // --- Кодовый замок ---
        KeypadController keypad = hit.collider.GetComponentInParent<KeypadController>();
        if (keypad != null)
        {
            keypad.OpenKeypad();
            return;
        }

        DoorController door = hit.collider.GetComponentInParent<DoorController>();
        if (door != null) { door.Interact(); return; }

        Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
        if (interactable != null) { interactable.OnInteract(); return; }
    }
}
