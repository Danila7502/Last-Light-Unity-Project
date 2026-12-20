using UnityEngine;
using System.Collections;

[RequireComponent(typeof(PlayerInteraction), typeof(CrowbarManager))]
public sealed class HammerManager : MonoBehaviour
{
    [SerializeField] Interactable pickup;
    [SerializeField] KeyCode equipKey = KeyCode.H;
    [SerializeField, Min(1)] int blowsRequired = 7;
    [SerializeField, Min(1)] float hitTimeout = 1.1f;
    float lastHit;
    bool aiming, queuedOnLock;
    [SerializeField] Vector3 grip = new Vector3(.21f, -.29f, .39f);
    [SerializeField] AudioClip impactSound;
    [SerializeField] AudioClip equipSound;
    AudioSource toolSound;
    PlayerInteraction interaction;
    CrowbarManager crowbar;
    Item hammer;
    Transform held;
    bool swinging, queued;
    int hits;

    public bool HasHammer => hammer && Inventory.Instance && Inventory.Instance.HasItem(hammer.itemName);
    public bool Equipped => held && held.gameObject.activeSelf;

    void Awake()
    {
        interaction = GetComponent<PlayerInteraction>();
        crowbar = GetComponent<CrowbarManager>();
        hammer = pickup.item;
        toolSound = gameObject.AddComponent<AudioSource>();
        toolSound.playOnAwake = false;
        pickup.reusablePickup = true;
        pickup.enabled = false;
    }

    public bool FireLit { get; private set; }
    internal bool PickupReady => pickup && pickup.enabled;
    Vector3 checkpoint;
    Quaternion facing;
    public void OnFireLit()
    {
        FireLit = true;
        checkpoint = transform.position;
        facing = transform.rotation;
    }

    public void ReturnToFire()
    {
        Stow();
        hits = 0;
        crowbar.Stow();
        GetComponent<FlashlightManager>()?.ForceTurnOff();
        if (HasHammer) Inventory.Instance.RemoveItems(hammer, 1);
        pickup.RestorePickup();
        pickup.enabled = true;
        GetComponent<PlayerMovement>().WakeAt(checkpoint, facing);
    }

    public void Reveal()
    {
        if (pickup && !HasHammer) pickup.enabled = true;
    }

    void Start()
    {
        // Copy only the geometry. The pickup colliders and interaction stay in the world.
        held = new GameObject("Held hammer").transform;
        held.SetParent(interaction.playerCamera.transform, false);
        held.gameObject.SetActive(false);
        foreach (var filter in pickup.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.TryGetComponent(out MeshRenderer source)) continue;
            var part = new GameObject(filter.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(held, false);
            part.transform.localPosition = pickup.transform.InverseTransformPoint(filter.transform.position);
            part.transform.localRotation = Quaternion.Inverse(pickup.transform.rotation) * filter.transform.rotation;
            Vector3 scale = pickup.transform.lossyScale;
            part.transform.localScale = Vector3.Scale(filter.transform.lossyScale,
                new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z));
            part.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        held.localScale = Vector3.one * .86f;
        Pose(0);
    }

    public void Stow()
    {
        StopAllCoroutines();
        swinging = queued = aiming = false;
        if (held) { Pose(0); held.gameObject.SetActive(false); }
    }

    void Update()
    {
        aiming = false;
        if (hits > 0 && Time.time - lastHit > hitTimeout) hits = 0;
        if (InventoryUI.IsModal || KeypadController.IsPanelOpen || Time.timeScale <= 0) return;
        if (!HasHammer)
        {
            if (Equipped) Stow();
            return;
        }
        if (Input.GetKeyDown(equipKey))
        {
            if (equipSound) toolSound.PlayOneShot(equipSound, .72f);
            if (Equipped) Stow();
            else
            {
                crowbar.Stow();
                GetComponent<FlashlightManager>()?.ForceTurnOff();
                held.gameObject.SetActive(true);
            }
        }
        if (!Equipped) return;
        var door = Target();
        if (!door) return;
        aiming = OnLock(door);
        if (!Input.GetMouseButtonDown(0)) return;
        if (swinging)
        {
            queued = true;
            queuedOnLock = aiming;
        }
        else StartCoroutine(Strike(door, aiming));
    }

    bool OnLock(DoorController door)
    {
        var eye = interaction.playerCamera.transform;
        return door.AimingAtLock(new Ray(eye.position, eye.forward));
    }

    DoorController Target()
    {
        Transform eye = interaction.playerCamera.transform;
        if (!PlayerInteraction.RaycastTarget(new Ray(eye.position, eye.forward), interaction.range, out var hit))
            return null;
        var door = hit.collider.GetComponentInParent<DoorController>();
        return door && door.CanBreach ? door : null;
    }

    public string Prompt => $"Взять молот в руки ({equipKey})";
    public string EquipHint => Equipped ? $"Чтобы убрать молот, нажмите {equipKey}"
        : $"Чтобы взять молот в руку, нажмите {equipKey}";

    void OnGUI()
    {
        if (!Equipped || InventoryUI.IsModal || KeypadController.IsPanelOpen || (!aiming && hits == 0)) return;
        DrawProgress((float)hits / blowsRequired, aiming || hits == blowsRequired
            ? hits == blowsRequired ? "Замок сбит" : "ЛКМ — ударить по замку"
            : null);
    }

    public static void DrawProgress(float progress, string label = null, float scale = 1, float lower = 0)
    {
        float width = Mathf.Min(Screen.width * .65f, 340);
        width *= scale;
        float x = (Screen.width - width) / 2, y = Screen.height * (.72f + lower) - 18;
        Color old = GUI.color;
        GUI.color = new Color(.05f,.06f,.07f,.88f);
        GUI.DrawTexture(new Rect(x,y-3,width,11*scale+6), Texture2D.whiteTexture);
        GUI.color = new Color(.95f,.77f,.46f);
        GUI.DrawTexture(new Rect(x+3,y,(width-6) * Mathf.Clamp01(progress),11*scale), Texture2D.whiteTexture);
        GUI.color = old;
        if (!string.IsNullOrEmpty(label)) GUI.Box(new Rect(x,y+21,width,28), label);
    }

    void Pose(float swing)
    {
        // The imported handle runs along local X, the head along local Y.
        held.localPosition = grip + new Vector3(-.14f, .075f, .1f) * swing;
        held.localRotation = Quaternion.Euler(12 + swing * 62, -8, -9 + swing * 17)
            * Quaternion.LookRotation(Vector3.right, Vector3.forward);
    }

    IEnumerator Strike(DoorController door, bool lockAtClick)
    {
        swinging = true;
        do
        {
            queued = false;
            for (float t = 0; t < .35f; t += Time.deltaTime)
            {
                Pose(Mathf.SmoothStep(0, -.32f, t / .35f));
                yield return null;
            }
            for (float t = 0; t < .12f; t += Time.deltaTime)
            {
                Pose(Mathf.SmoothStep(-.32f, 1, t / .12f));
                yield return null;
            }
            Pose(1);
            if (!InventoryUI.IsModal && !KeypadController.IsPanelOpen && HasHammer && door && Target() == door)
            {
                bool landed = lockAtClick && OnLock(door);
                if (landed)
                {
                    if (Time.time - lastHit > hitTimeout) hits = 0;
                    hits++;
                    lastHit = Time.time;
                }
                door.HammerImpact(impactSound, landed && hits >= blowsRequired);
            }
            for (float t = 0; t < .41f; t += Time.deltaTime)
            {
                Pose(Mathf.SmoothStep(1, 0, t / .41f));
                yield return null;
            }
            Pose(0);
            lockAtClick = queuedOnLock;
        } while (queued && !InventoryUI.IsModal && door && Target() == door);
        swinging = false;
    }
}
