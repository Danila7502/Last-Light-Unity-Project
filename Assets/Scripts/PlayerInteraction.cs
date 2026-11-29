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

    void Update()
    {
        if (InventoryUI.IsModal || (activeWires != null && activeWires.IsOpen))
            return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool hasHit = GeneratorWires.RaycastInteraction(ray, range, out RaycastHit hit);

        Nail nailHit = hasHit ? hit.collider.GetComponentInParent<Nail>() : null;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (nailHit != null && !nailHit.isPulled)
            {
                currentNail = nailHit;
                holdTimer = 0f;
                holding = true;
            }
            else if (hasHit)
            {
                HandleInstantInteraction(hit);
            }
        }

        if (holding && currentNail != null)
        {
            if (Input.GetKey(KeyCode.E))
            {
                holdTimer += Time.deltaTime;

                CrowbarManager crowbar = GetComponent<CrowbarManager>();
                if (crowbar != null)
                {
                    crowbar.StartPrying();
                }

                // Запускаем звук скрежета
                currentNail.PlayPryingSound();

                if (holdProgressImage != null)
                {
                    holdProgressImage.gameObject.SetActive(true);
                    holdProgressImage.fillAmount = holdTimer / nailHoldTime;
                }

                if (holdTimer >= nailHoldTime)
                {
                    if (currentNail.owner != null && currentNail.owner.CanPullNail(currentNail))
                        currentNail.Pull(); // Тут скрежет остановится и сыграет "чпок"
                    else
                        Debug.Log("Невозможно. Нужен лом.");

                    ResetHold();
                }
            }
            else
            {
                ResetHold();
            }
        }
        else
        {
            if (holdProgressImage != null)
                holdProgressImage.gameObject.SetActive(false);
        }
    }

    void ResetHold()
    {
        holding = false;
        CrowbarManager crowbar = GetComponent<CrowbarManager>();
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
