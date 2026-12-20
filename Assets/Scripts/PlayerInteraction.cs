using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerInteraction : MonoBehaviour
{
    private const float PickupAimTolerance = 0.035f;

    [Header("Ray")]
    public float range = 3f;
    public Camera playerCamera;

    [Header("Nail Hold")]
    public float nailHoldTime = 2f;
    public Image holdProgressImage;

    private Nail currentNail;
    private float holdTimer = 0f;
    private bool holding = false;

    private GeneratorWires activeWires;
    private CrowbarManager crowbar;
    private StoveFireManager lightingStove;

    void OnGUI()
    {
        if (InventoryUI.IsModal || KeypadController.IsPanelOpen) return;
        if (holding && currentNail) HammerManager.DrawProgress(GetPryProgress(currentNail), null, .68f, .065f);
        else if (lightingStove && lightingStove.IsLighting())
            HammerManager.DrawProgress(lightingStove.GetLightingProgress(), null, .8f, .055f);
    }

    private void Awake() => crowbar = GetComponent<CrowbarManager>();

    public float GetPryProgress(Nail nail) => holding && currentNail == nail && nailHoldTime > 0f
        ? Mathf.Clamp01(holdTimer / nailHoldTime) : 0f;

    public static bool RaycastTarget(Ray ray, float range, out RaycastHit hit)
    {
        bool found = RaycastScene(ray, range, out hit);
        if (found)
        {
            GeneratorWires.ResolveInteraction(ray, range, ref hit);
            EndingSequence.ResolveLetter(ray, range, ref hit);

            if (hit.collider.GetComponentInParent<Nail>() == null &&
                hit.collider.GetComponentInParent<BoardedDoor>() is BoardedDoor door &&
                door.TryGetNailHit(ray, Mathf.Min(range, hit.distance + 0.18f), out RaycastHit nailHit))
            {
                hit = nailHit;
            }
            if (HasInteraction(hit.collider))
                return true;
        }

        Vector3 axis = Mathf.Abs(ray.direction.y) > 0.99f ? Vector3.forward : Vector3.up;
        Vector3 right = Vector3.Cross(axis, ray.direction).normalized * PickupAimTolerance;
        Vector3 up = Vector3.Cross(ray.direction, right);
        float nearest = range;
        bool foundPickup = false;
        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = i < 2 ? right : up;
            if ((i & 1) != 0)
                offset = -offset;
            Ray nearby = new Ray(ray.origin, (ray.direction + offset).normalized);
            if (!RaycastScene(nearby, nearest, out RaycastHit candidate) ||
                candidate.collider.GetComponentInParent<Interactable>() is not { IsAvailablePickup: true })
                continue;

            nearest = candidate.distance;
            hit = candidate;
            foundPickup = true;
        }

        return found || foundPickup;
    }

    private static bool RaycastScene(Ray ray, float range, out RaycastHit hit)
    {
        if (!Physics.Raycast(ray, out hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            return false;
        if (CanBlockInteractionRay(hit.collider))
            return true;

        float nearest = float.PositiveInfinity;
        foreach (RaycastHit candidate in Physics.RaycastAll(ray, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            if (candidate.distance >= nearest || !CanBlockInteractionRay(candidate.collider))
                continue;
            hit = candidate;
            nearest = candidate.distance;
        }
        return !float.IsPositiveInfinity(nearest);
    }

    internal static bool CanBlockInteractionRay(Collider collider)
    {
        return collider.GetComponentInParent<PlayerInteraction>() == null &&
            (!collider.isTrigger || HasInteraction(collider));
    }

    private static bool HasInteraction(Collider collider)
    {
        // Проверяем Interactable отдельно — если компонент отключён, предмет недоступен
        Interactable interactable = collider.GetComponentInParent<Interactable>();
        if (interactable != null && !interactable.enabled)
            return false;

        return interactable != null ||
            collider.GetComponentInParent<GeneratorWires>() != null ||
            collider.GetComponentInParent<KeypadController>() != null ||
            collider.GetComponentInParent<CrateLid>() != null ||
            collider.GetComponentInParent<DoorController>() != null ||
            collider.GetComponentInParent<Nail>() != null ||
            collider.GetComponentInParent<VHSTape>() != null ||
            collider.GetComponentInParent<Guitar>() != null ||
            collider.GetComponentInParent<StoveFireManager>() != null ||
            collider.GetComponentInParent<ThoughtTrigger>() != null ||
            collider.GetComponentInParent<SoundInteractable>() != null;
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
        StoveFireManager stoveHit = hasHit ? hit.collider.GetComponentInParent<StoveFireManager>() : null;
        if (lightingStove && lightingStove != stoveHit && lightingStove.IsLighting())
            lightingStove.CancelLighting();
        lightingStove = stoveHit;

#if ENABLE_INPUT_SYSTEM
        var interactKey = Keyboard.current?.eKey;
        bool pressed = interactKey?.wasPressedThisFrame ?? Input.GetKeyDown(KeyCode.E);
        bool held = interactKey?.isPressed ?? Input.GetKey(KeyCode.E);
#else
        bool pressed = Input.GetKeyDown(KeyCode.E);
        bool held = Input.GetKey(KeyCode.E);
#endif

        if (pressed)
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
            else if (stoveHit != null)
            {
                stoveHit.OnInteract();
            }
            else if (hasHit)
            {
                HandleInstantInteraction(hit);
            }
        }

        // === ЛОГИКА УДЕРЖАНИЯ ДЛЯ ПЕЧИ (ПЕРЕД return!) ===
        if (stoveHit != null && stoveHit.IsLighting())
        {
            if (!held)
            {
                stoveHit.CancelLighting();
            }
            else
            {
                stoveHit.UpdateLighting(Time.deltaTime);
            }

            if (holdProgressImage != null)
            {
                holdProgressImage.gameObject.SetActive(true);
                holdProgressImage.fillAmount = stoveHit.GetLightingProgress();
            }
            return; // Прерываем, чтобы не сбрасывать прогресс-бар
        }
        // =================================================
        // =================================================

        if (!holding)
        {
            if (holdProgressImage != null)
                holdProgressImage.gameObject.SetActive(false);
            return;
        }

        if (!held || currentNail == null || nailHit != currentNail ||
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

        KeypadController keypad = hit.collider.GetComponentInParent<KeypadController>();
        if (keypad != null)
        {
            keypad.OpenKeypad();
            return;
        }

        DoorController door = hit.collider.GetComponentInParent<DoorController>();
        if (door != null)
        {
            door.Interact();
            return;
        }

        Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
        if (interactable != null)
        {
            interactable.OnInteract();
            return;
        }

        VHSTape vhsTape = hit.collider.GetComponentInParent<VHSTape>();
        if (vhsTape != null)
        {
            vhsTape.OnInteract();
            return;
        }

        Guitar guitar = hit.collider.GetComponentInParent<Guitar>();
        if (guitar != null)
        {
            guitar.OnInteract();
            return;
        }

        ThoughtTrigger thoughtTrigger = hit.collider.GetComponentInParent<ThoughtTrigger>();
        if (thoughtTrigger != null)
        {
            thoughtTrigger.OnInteract();
            return;
        }

        SoundInteractable soundObj = hit.collider.GetComponentInParent<SoundInteractable>();
        if (soundObj != null)
        {
            soundObj.OnInteract();
            return;
        }
    }
}
