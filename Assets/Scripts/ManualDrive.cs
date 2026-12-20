using System.Collections;
using UnityEngine;

public sealed class ManualDrive : MonoBehaviour
{
    [SerializeField] Transform wheel;
    [SerializeField] Camera eye;
    [SerializeField] FadeController fade;
    [SerializeField] WindowHaunting haunting;
    [SerializeField] Light sun;
    [SerializeField] AudioClip ratchet;
    [SerializeField] Shader fogShader;
    [Header("Birds")]
    [SerializeField] FlyInCircle gullTemplate;
    readonly FlyInCircle[] closeGulls = new FlyInCircle[2];
    public AudioClip[] gullCalls = new AudioClip[4];
    public AudioClip[] alarmCalls = new AudioClip[4];
    [Range(0,1)] public float gullVolume = .065f;
    [Range(0,1)] public float alarmVolume = .34f;
    [Header("Seconds of stable light per round")]
    [Min(12)] public float roundTime = 21;
    [Range(.2f,.8f)] public float wheelAimRadius = .59f;

    LighthouseLeverPuzzle puzzle;
    LighthouseBeam beam;
    DoorController door;
    HammerManager hammer;
    AudioSource clicks;
    Material fog;
    Texture2D vignette;
    Vector3 pivot, handleOffset;
    float nextKnock, driveTime;
    Quaternion startRotation;
    float angle, targetAngle, power, darkness, stability, grace, lastClick, nextPull, flash, fogLevel;
    int round, step, slipped, secondSlip, hint, disruptions;
    int[] code = {0,1,2};
    static readonly string[] Names = {"III","II","I"};
    bool ready, pumping, aimed, balancing;
    public bool Playing => ready && pumping;
    float intensity => (round + stability / roundTime) / 3f;
    public float Alarm => ready ? Mathf.Clamp01(.36f + .6f * intensity + darkness) : 0;

    void Start()
    {
        hammer = FindFirstObjectByType<HammerManager>();
        startRotation = wheel.rotation;
        var rim = wheel.GetComponentInChildren<MeshRenderer>();
        pivot = rim.transform.position;
        // The crank projects past the circular rim. Include the moving grip in the target.
        var axis = wheel.forward;
        var offset = rim.bounds.center - pivot;
        handleOffset = Vector3.ProjectOnPlane(offset, axis).normalized * .30f
                     + axis * Mathf.Sign(Vector3.Dot(offset, axis)) * .2f;
        clicks = wheel.gameObject.AddComponent<AudioSource>();
        clicks.spatialBlend = 1;
        clicks.minDistance = 1;
        clicks.maxDistance = 6;
        clicks.dopplerLevel = 0;
        vignette = new Texture2D(128,128,TextureFormat.RGBA32,false);
        for (int y=0;y<128;y++)
        for (int x=0;x<128;x++)
        {
            float d = new Vector2(x-63.5f,y-63.5f).magnitude / 64;
            vignette.SetPixel(x,y,new Color(0,0,0,Mathf.SmoothStep(0,1,d)));
        }
        vignette.Apply();
        fog = new Material(fogShader);
        fog.SetFloat("_Density",0);
        foreach (float radius in new[]{10f,16f})
        {
            var bank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bank.name = "Island darkness";
            bank.transform.SetParent(transform,false);
            bank.transform.position = new Vector3(15,28,-40);
            bank.transform.localScale = new Vector3(radius*2,30,radius*2);
            bank.GetComponent<Collider>().enabled = false;
            var renderer = bank.GetComponent<Renderer>();
            renderer.sharedMaterial = fog;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    public void Begin(LighthouseLeverPuzzle puzzle, LighthouseBeam beam, DoorController door)
    {
        this.puzzle=puzzle;
        this.beam=beam;
        this.door=door;
        hammer.Stow();
        hammer.GetComponent<CrowbarManager>().Stow();
        ready=true;
        pumping=balancing=false;
        power=darkness=stability=grace=flash=0;
        round=step=0;
        slipped=secondSlip=hint=-1;
        driveTime=0;
        lastClick=-1;
        nextPull=0;
        nextKnock=4;
        if (gullTemplate)
        {
            for (int i=0;i<closeGulls.Length;i++)
            {
                var bird = Instantiate(gullTemplate, beam.LanternCenter, Quaternion.identity);
                closeGulls[i]=bird;
                bird.ConfigureFlyby(i);
            }
        }
    }

    void ClearGulls()
    {
        foreach (var bird in closeGulls)
            if (bird) Destroy(bird.gameObject);
    }

    bool Aiming()
    {
        var ray = new Ray(eye.transform.position, eye.transform.forward);
        Vector3 axis = startRotation * Vector3.forward;
        Vector3 grip = pivot + Quaternion.AngleAxis(angle,axis)*handleOffset;
        return AimNear(ray, pivot, wheelAimRadius) || AimNear(ray, grip, .30f);
    }

    bool AimNear(Ray ray, Vector3 target, float radius)
    {
        Vector3 offset = target-ray.origin;
        float distance = Vector3.Dot(offset,ray.direction);
        if (distance<=0 || offset.sqrMagnitude>3.3f*3.3f ||
            (ray.GetPoint(distance)-target).sqrMagnitude>radius*radius) return false;
        // Check the line to the mechanism, even when the reticle is beside the rim.
        return !Physics.Raycast(ray.origin,offset,out var hit,Mathf.Max(0,offset.magnitude-.32f),
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(wheel);
    }

    void Update()
    {
        float dt=Time.deltaTime;
        float danger = ready ? Mathf.Clamp01(.26f + .66f*intensity + darkness + .13f*(1-power)) : 0;
        haunting.tension = Mathf.MoveTowards(haunting.tension,danger,dt*.35f);
        fogLevel = Mathf.MoveTowards(fogLevel,ready ? 1 : haunting.Fog,dt*.3f);
        fog.SetFloat("_Density",fogLevel);
        fog.SetFloat("_Relief",haunting.FogRelief * (1 - Mathf.Clamp01(haunting.tension * 3)));
        fog.SetFloat("_Top",Mathf.Lerp(30,48,haunting.tension));
        if (!ready || InventoryUI.IsModal || dt<=0) return;
        aimed=Aiming();
        driveTime+=dt;
        if (aimed && Input.GetMouseButtonDown(0) && driveTime-lastClick>=.17f)
        {
            lastClick=driveTime;
            targetAngle+=56;
            if (ratchet) clicks.PlayOneShot(ratchet,.23f);
            float cap = balancing ? .5f + (round + stability/roundTime)/6f : .5f;
            power=Mathf.Min(cap,power+(pumping ? .026f : .07f));
            pumping=true;
            if (!balancing && power>=.5f)
            {
                balancing=true;
                NewCode();
                grace=6;
                ThoughtsManager.TriggerThought("drive_levers");
            }
        }
        float turn=Mathf.MoveTowards(angle,targetAngle,dt*365);
        wheel.RotateAround(pivot,startRotation*Vector3.forward,turn-angle);
        angle=turn;
        if (!pumping) return;
        if (driveTime>=nextKnock)
        {
            haunting.DoorNoise(door.audioSource);
            nextKnock=driveTime+Mathf.Lerp(Random.Range(7f,11f),Random.Range(2.4f,4f),intensity);
        }
        flash=Mathf.Min(1,flash+dt*6);
        grace=Mathf.Max(0,grace-dt);
        if (grace<=0 && driveTime-lastClick>.22f)
            power=Mathf.Max(0,power-dt*(balancing ? .057f+.013f*round : .076f));
        darkness=Mathf.MoveTowards(darkness,power<.055f ? 1 : 0,dt*(power<.055f ? .24f : .8f));
        beam.Drive(power);
        if (darkness>=1) { StartCoroutine(Lose()); return; }
        if (!balancing || step<3 || slipped>=0 || power<.34f+.05f*round) return;
        stability=Mathf.Min(roundTime,stability+dt);
        int waves=round+2;
        if (disruptions < waves && stability >= roundTime * (disruptions+1) / (waves+1))
        {
            disruptions++;
            slipped=Random.Range(0,3);
            puzzle.SetHandle(slipped,false);
            if (round>0 && disruptions>1)
            {
                secondSlip=(slipped+Random.Range(1,3))%3;
                puzzle.SetHandle(secondSlip,false);
            }
            nextPull=driveTime+.2f;
            return;
        }
        if (stability<roundTime) return;
        if (round==2)
        {
            if (power>=.999f) StartCoroutine(Win());
            return;
        }
        round++;
        for (int i=0;i<3;i++) puzzle.SetHandle(i,false);
        NewCode();
        grace=2;
    }

    void NewCode()
    {
        int old=code[0];
        do {
            for (int i=2;i>0;i--)
            {
                int j=Random.Range(0,i+1);
                (code[i],code[j])=(code[j],code[i]);
            }
        } while (old==code[0] && round>0);
        step=0;
        stability=0;
        slipped=secondSlip=hint=-1;
        disruptions=0;
        nextPull=driveTime+.25f;
    }

    public void Pull(int index)
    {
        if (!Playing || !balancing || driveTime<nextPull || InventoryUI.IsModal) return;
        nextPull=driveTime+.3f;
        if (slipped>=0)
        {
            if (round==2 && index==secondSlip)
            {
                power=Mathf.Max(0,power-.20f);
                StartCoroutine(Reject(index));
                return;
            }
            if (index==slipped || index==secondSlip)
            {
                puzzle.SetHandle(index,true);
                if (index==slipped) slipped=secondSlip;
                secondSlip=-1;
            }
            else
            {
                power=Mathf.Max(0,power-.16f);
            }
            return;
        }
        if (step==3) return;
        if (index==code[step])
        {
            puzzle.SetHandle(index,true);
            step++;
            hint=-1;
        }
        else
        {
            hint=code[step];
            power=Mathf.Max(0,power-.16f);
            if (System.Array.IndexOf(code,index)>=step)
                StartCoroutine(Reject(index));
        }
    }

    IEnumerator Reject(int i)
    {
        puzzle.SetHandle(i,true);
        yield return new WaitForSeconds(.14f);
        puzzle.SetHandle(i,false);
    }

    string Instruction()
    {
        if (!balancing) return "ЛКМ по вороту — доведите свет до половины";
        if (power<.30f) return "Свет гаснет! Крутите ворот — ЛКМ";
        if (secondSlip>=0 && round==2) return $"По порядку (E)    {Names[slipped]} → {Names[secondSlip]}";
        if (secondSlip>=0) return $"Верните рычаги {Names[slipped]} и {Names[secondSlip]} (E)";
        if (slipped>=0) return "Сбился рычаг " + Names[slipped] + " — верните его (E)";
        if (step<3) return hint>=0 ? "Следующий рычаг — " + Names[hint] + " (E)" :
            $"Подберите порядок рычагов (E)   {step}/3";
        if (power<.34f+.05f*round) return "Свет слабеет! Крутите ворот (ЛКМ)";
        return stability>=roundTime ? "Последний рывок! Крутите ворот" :
            $"Поддерживайте свет • ЛКМ     {Mathf.CeilToInt(roundTime-stability)} с";
    }

    void OnGUI()
    {
        if (!ready || InventoryUI.IsModal) return;
        Color old=GUI.color;
        if (darkness>0)
        {
            GUI.color=new Color(1,1,1,Mathf.Min(1,darkness*2));
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),vignette);
            GUI.color=new Color(0,0,0,darkness*darkness);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=old;
        }
        float w=Mathf.Min(430,Screen.width*.75f), x=(Screen.width-w)/2;
        if (aimed) GUI.Box(new Rect(Screen.width/2-34,Screen.height/2+20,68,25),"ЛКМ");
        if (!pumping) { GUI.Box(new Rect(x,48,w,28),"Найдите ворот и вращайте его — ЛКМ"); return; }
        GUI.color=new Color(1,1,1,flash);
        GUI.Box(new Rect(x,38,w,77),"Удерживаем свет...");
        GUI.color=new Color(.14f,.15f,.17f,flash);
        GUI.DrawTexture(new Rect(x+10,65,w-20,10),Texture2D.whiteTexture);
        GUI.color=new Color(.97f,.78f,.43f,flash);
        GUI.DrawTexture(new Rect(x+10,65,(w-20)*power,10),Texture2D.whiteTexture);
        GUI.color=new Color(1,1,1,flash);
        float cap = balancing ? .5f + (round + stability/roundTime)/6f : .5f;
        GUI.DrawTexture(new Rect(x+9+(w-20)*cap,62,2,16),Texture2D.whiteTexture);
        GUI.Label(new Rect(x+14,82,w-28,28),Instruction());
        GUI.color=old;
    }

    IEnumerator Lose()
    {
        ClearGulls();
        ready=false;
        beam.SetLit(false);
        var movement=hammer.GetComponent<PlayerMovement>();
        var input=hammer.GetComponent<PlayerInteraction>();
        movement.enabled=input.enabled=false;
        fade.fadeImage.color=Color.black;
        yield return new WaitForSeconds(.85f);
        puzzle.RetryFromStove();
        door.EndManualDrive(false);
        hammer.ReturnToFire();
        wheel.RotateAround(pivot,startRotation*Vector3.forward,-angle);
        angle=targetAngle=0;
        haunting.tension=0;
        fogLevel=0;
        yield return fade.OpenEyes();
        movement.enabled=input.enabled=true;
        ThoughtsManager.TriggerThought("fire_hammer");
    }

    IEnumerator Win()
    {
        ClearGulls();
        ready=false;
        puzzle.FinishDrive();
        beam.SetLit(true);
        door.EndManualDrive(true);
        FindFirstObjectByType<ExitLockPuzzle>()?.EnableExit();
        haunting.banished=true;
        DoorController.isBlackoutActive=false;
        foreach (var lamp in FindObjectsByType<LampController>(FindObjectsSortMode.None))
            lamp.SetPower(true);
        foreach (var tv in FindObjectsByType<GeneratorPowerEffects>(FindObjectsSortMode.None))
            tv.RestorePower();
        hammer.GetComponent<FlashlightManager>()?.SetBroken(false);
        ThoughtsManager.TriggerThought("drive_won");
        if (sun.TryGetComponent(out StormLightning storm)) storm.enabled=false;
        float density=RenderSettings.fogDensity, intensity=sun.intensity;
        Color initial=sun.color, mist=RenderSettings.fogColor;
        var rain=FindFirstObjectByType<RainFollow>();
        for (float t=0;t<=18;t+=Time.deltaTime)
        {
            float k=Mathf.SmoothStep(0,1,t/17.9f);
            if (rain) rain.SetDawnProgress(k);
            sun.intensity=Mathf.Lerp(intensity,.32f,k);
            sun.color=Color.Lerp(initial,new Color(.94f,.96f,1f),k);
            RenderSettings.fogDensity=density*(1-.28f*k);
            RenderSettings.fogColor=Color.Lerp(mist,new Color(.50f,.55f,.61f),k);
            yield return null;
        }
    }

    void OnDestroy()
    {
        ClearGulls();
        if (fog) Destroy(fog);
        if (vignette) Destroy(vignette);
    }
}
