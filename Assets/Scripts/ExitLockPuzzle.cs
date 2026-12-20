using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(DoorController))]
public sealed class ExitLockPuzzle : MonoBehaviour
{
    [SerializeField] Interactable pickup;
    [SerializeField] GameObject pickModel;
    [SerializeField] Camera eye;
    [SerializeField] AudioClip click;
    [SerializeField] AudioClip success;
    public static bool Active { get; private set; }
    public static int ClosedFrame { get; private set; } = -1;
    readonly Transform[] picks = new Transform[3];
    readonly float[] angles = new float[3], targets = new float[3];
    readonly bool[] aligned = new bool[3];
    const float PickLength = .049f;
    const float Tilt = 32f;
    const float Tolerance = 2.5f;
    Item kit;
    DoorController door;
    PlayerMovement player;
    Image crosshair;
    bool available, requested, crosshairVisible;
    internal bool Available => available;
    internal bool NeedsPicks => requested;
    internal bool HasPicks => Inventory.Instance.HasItem(kit.itemName);
    int drag = -1, count;
    float finishAt, offset;
    Vector3 savedPosition, center;
    Quaternion savedRotation;
    GameObject rig;
    AudioSource sound;

    void Awake()
    {
        door = GetComponent<DoorController>();
        kit = pickup.item;
        pickup.enabled = false;
        player = eye.GetComponentInParent<PlayerMovement>();
        crosshair = FindFirstObjectByType<CrosshairController>()?.crosshairImage;
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        for (int i=0;i<3;i++)
        {
            angles[i] = (1-i)*55;
            targets[i] = angles[i] + (Random.value < .5f ? -1 : 1)*Random.Range(10f,21f);
        }
    }

    public void EnableExit() => available = true;
    public string Prompt => !available || !door.isLocked ? "" :
        !requested ? "Нажмите E" : Inventory.Instance.HasItem(kit.itemName) ?
            "E — открыть отмычками" : "Нужны отмычки";
    public bool TryUse()
    {
        if (!available) return false;
        if (!requested)
        {
            requested = true;
            pickup.enabled = true;
            if (door.lockedSound) sound.PlayOneShot(door.lockedSound);
            ThoughtsManager.TriggerThought("need_picks");
        }
        else if (!Active && Inventory.Instance.HasItem(kit.itemName)) Open();
        else if (!Active && door.lockedSound) sound.PlayOneShot(door.lockedSound);
        return true;
    }

    void Open()
    {
        var panel = transform.GetChild(0);
        Vector3 normal = panel.right;
        savedPosition = eye.transform.position;
        savedRotation = eye.transform.rotation;
        if (Vector3.Dot(savedPosition-panel.position,normal)<0) normal=-normal;
        center = panel.TransformPoint(new Vector3(0,-.2555f,.438f))+normal*.078f;
        MeshRenderer cylinder=null;
        foreach (var mesh in panel.GetComponentsInChildren<MeshRenderer>())
        {
            if (mesh.name == "Цилиндр" || mesh.name == "Cylinder") { cylinder=mesh; break; }
            if (!cylinder && mesh.bounds.size.magnitude<=.21f) cylinder=mesh;
        }
        if (cylinder)
        {
            var t=cylinder.transform;
            var bounds=cylinder.localBounds;
            var e=bounds.extents;
            float depth=Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.right*e.x),normal))
                       +Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.up*e.y),normal))
                       +Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.forward*e.z),normal));
            center=t.TransformPoint(bounds.center)+normal*depth;
        }
        Active = true;
        player.GetComponent<HammerManager>()?.Stow();
        player.GetComponent<CrowbarManager>()?.Stow();
        player.GetComponent<FlashlightManager>()?.ForceTurnOff();
        player.enabled = false;
        if (crosshair) { crosshairVisible=crosshair.enabled; crosshair.enabled=false; }
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        float distance=Mathf.Max(eye.nearClipPlane+.060f,.076f/Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Max(1,1/eye.aspect));
        eye.transform.SetPositionAndRotation(center+normal*distance,
            Quaternion.LookRotation(-normal,Vector3.up));
        rig = new GameObject("Отмычки");
        rig.transform.SetPositionAndRotation(center,eye.transform.rotation);
        var lightObject = new GameObject("Свет замка");
        lightObject.transform.SetParent(rig.transform,false);
        lightObject.transform.localPosition = new Vector3(-.12f,.14f,-.21f);
        var light = lightObject.AddComponent<Light>();
        light.range=.65f;
        light.intensity=.11f;
        light.color=new Color(1,.89f,.7f);
        for (int i=0;i<4;i++)
        {
            var pivot=new GameObject("Отмычка "+(i+1)).transform;
            pivot.SetParent(rig.transform,false);
            pivot.localPosition=Vector3.forward*.003f;
            var model=Instantiate(pickModel,pivot,false).transform;
            var mesh=model.GetComponentInChildren<MeshRenderer>();
            var b=mesh.localBounds;
            // Use scaled mesh axes so the Blender import rotation cannot swap length and thickness.
            Vector3[] axes={Vector3.right,Vector3.up,Vector3.forward};
            for (int j=0;j<3;j++)
                axes[j]=mesh.transform.TransformVector(Vector3.Scale(axes[j],b.size));
            System.Array.Sort(axes,(a,bAxis)=>bAxis.sqrMagnitude.CompareTo(a.sqrMagnitude));
            Vector3 handle=axes[0];
            // The narrow tip extends farther from the mesh origin than the handle.
            if (Vector3.Dot(handle,mesh.transform.TransformVector(b.center))>0) handle=-handle;
            model.localScale*=PickLength/Mathf.Max(.00001f,handle.magnitude);
            model.rotation=pivot.rotation*Quaternion.Inverse(Quaternion.LookRotation(axes[2],handle))*model.rotation;
            model.position+=pivot.position+pivot.up*(PickLength*.5f+.004f)-mesh.transform.TransformPoint(b.center);
            if (i<3)
            {
                picks[i]=pivot;
                Rotate(i);
            }
            else
            {
                // Fixed tensioner: roll around its own shaft, keeping the tip in the keyway.
                pivot.localPosition+=Vector3.down*.002f;
                pivot.localScale=Vector3.one*1.28f;
                pivot.localRotation=Quaternion.Euler(0,0,180f)*Quaternion.Euler(-51f,0,0)*Quaternion.Euler(0,76f,0);
            }
        }
    }

    static Quaternion PickRotation(float angle) => Quaternion.Euler(0,0,angle)*Quaternion.Euler(-Tilt,0,0);
    void Rotate(int i) => picks[i].localRotation=PickRotation(angles[i])*Quaternion.Euler(0,32f,0);

    void Update()
    {
        if (!Active) return;
        if (finishAt>0)
        {
            if (Time.time>=finishAt) { Close(); door.OpenExit(); }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        var ray=eye.ScreenPointToRay(Input.mousePosition);
        if (!new Plane(rig.transform.forward,center-rig.transform.forward*.013f).Raycast(ray,out var distance)) return;
        var local=rig.transform.InverseTransformPoint(ray.GetPoint(distance));
        float angle=Mathf.Atan2(-local.x,local.y)*Mathf.Rad2Deg;
        if (Input.GetMouseButtonDown(0) && local.y>0 && local.magnitude>.0025f && local.magnitude<.068f)
        {
            float best=15;
            for (int i=0;i<3;i++)
            {
                float diff=Mathf.Abs(Mathf.DeltaAngle(angles[i],angle));
                if (diff<best) { drag=i; best=diff; offset=angles[i]-angle; }
            }
        }
        if (!Input.GetMouseButton(0))
        {
            drag=-1;
            if (count==3)
            {
                finishAt=Time.time+.55f;
                if (success) sound.PlayOneShot(success,.6f);
            }
            return;
        }
        if (drag<0 || local.y<0 || local.magnitude<.001f) return;
        int n=drag;
        float basis=(1-n)*55, old=angles[n];
        angles[n]=Mathf.Clamp(angle+offset,basis-24,basis+24);
        bool inside=Mathf.Abs(angles[n]-targets[n])<=Tolerance;
        bool crossed=(old-targets[n])*(angles[n]-targets[n])<0;
        if (!aligned[n] && (inside || crossed) && click) sound.PlayOneShot(click);
        if (aligned[n]!=inside) count+=inside ? 1 : -1;
        aligned[n]=inside;
        Rotate(n);
    }

    void OnGUI()
    {
        if (!Active) return;
        var old = GUI.color;
        for (int i=0;i<3;i++)
        {
            Vector3 position=eye.WorldToScreenPoint(picks[i].TransformPoint(Vector3.up*.061f));
            GUI.color=drag==i ? new Color(1,.79f,.39f) : Color.white;
            GUI.Box(new Rect(position.x-11, Screen.height-position.y-11,22,22),
                (i+1).ToString());
        }
        GUI.color=old;
        GUI.Box(new Rect(12,Screen.height-56,Mathf.Min(330,Screen.width*.5f-32),44),
            $"На щелчке отпустите ЛКМ     {count}/3\nEsc — отойти");
    }

    void Close()
    {
        Active=false;
        ClosedFrame=Time.frameCount;
        drag=-1;
        Destroy(rig);
        eye.transform.SetPositionAndRotation(savedPosition,savedRotation);
        player.enabled=true;
        if (crosshair) crosshair.enabled=crosshairVisible;
        Cursor.visible=false;
        Cursor.lockState=CursorLockMode.Locked;
    }

    void OnDisable() { if (Active && rig) Close(); }
}
