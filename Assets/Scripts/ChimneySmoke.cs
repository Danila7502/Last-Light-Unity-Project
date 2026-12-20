using UnityEngine;

public sealed class ChimneySmoke : MonoBehaviour
{
    [SerializeField] Shader smokeShader;
    [SerializeField] GeneratorRepair generator;
    [SerializeField] Transform engine, stove;
    [SerializeField] GameObject fire;
    public Vector3 exhaust = new Vector3(-4.449f,10.55f,-6.982f);
    public Vector3 chimney = new Vector3(7.092f,7.83f,1.607f);
    Material smoke;
    ParticleSystem motorCloud, houseCloud;

    void Start()
    {
        smoke = new Material(smokeShader);
        motorCloud = Make(engine, exhaust, false);
        houseCloud = Make(stove, chimney, true);
    }

    ParticleSystem Make(Transform anchor, Vector3 socket, bool house)
    {
        var obj = new GameObject(house ? "Дым печи" : "Выхлоп");
        obj.transform.SetPositionAndRotation(anchor.TransformPoint(socket), Quaternion.Euler(-90,0,0));
        obj.transform.SetParent(transform,true);
        var ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake=false;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.scalingMode=ParticleSystemScalingMode.Shape;
        main.startLifetime=house ? 5.5f : 3.2f;
        main.startSpeed=new ParticleSystem.MinMaxCurve(.72f,1.05f);
        main.startSize=house ? 1.7f : .89f;
        main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
        main.startColor=house ? new Color(.56f,.6f,.63f,.24f) : new Color(.23f,.25f,.28f,.35f);
        var shape=ps.shape;
        shape.shapeType=ParticleSystemShapeType.Cone;
        shape.angle=6;
        shape.radius=house ? .065f : .018f;
        var emission=ps.emission;
        emission.rateOverTime=house ? 12 : 16;
        var size=ps.sizeOverLifetime;
        size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.1f,1,1));
        var wind=ps.velocityOverLifetime;
        wind.enabled=true;
        wind.space=ParticleSystemSimulationSpace.World;
        wind.x=new ParticleSystem.MinMaxCurve(.8f,AnimationCurve.Linear(0,.02f,1,1));
        wind.y=new ParticleSystem.MinMaxCurve(0,AnimationCurve.Linear(0,0,1,0));
        wind.z=new ParticleSystem.MinMaxCurve(.3f,AnimationCurve.Linear(0,0,1,1));
        var noise=ps.noise;
        noise.enabled=true;
        noise.strength=.13f;
        noise.frequency=.65f;
        noise.scrollSpeed=.27f;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(.6f,0),new GradientAlphaKey(1,.16f),new GradientAlphaKey(0,1)});
        var colors=ps.colorOverLifetime;
        colors.enabled=true;
        colors.color=gradient;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=smoke;
        return ps;
    }

    void Update()
    {
        Set(motorCloud,generator.IsRunning && generator.HasPower);
        Set(houseCloud,fire.activeInHierarchy);
    }

    static void Set(ParticleSystem ps,bool running)
    {
        if (running && !ps.isPlaying) ps.Play();
        if (!running && ps.isEmitting) ps.Stop(true,ParticleSystemStopBehavior.StopEmitting);
    }

    void OnDestroy() { if (smoke) Destroy(smoke); }
}
