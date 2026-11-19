using UnityEngine;

[RequireComponent(typeof(Light))]
public class Flicker : MonoBehaviour
{
    public float minIntensity = 1f;
    public float maxIntensity = 2f;
    public float speed = 5f;

    [SerializeField] private Light fillLight;
    [SerializeField] private Renderer bulb;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private Light mainLight;
    private float fillIntensity;
    private Color bulbEmission;
    private MaterialPropertyBlock bulbProperties;
    private float seed;

    void Start()
    {
        mainLight = GetComponent<Light>();
        seed = Random.Range(0f, 1000f);
        if (fillLight != null)
            fillIntensity = fillLight.intensity;
        if (bulb != null && bulb.sharedMaterial != null && bulb.sharedMaterial.HasProperty(EmissionColorId))
        {
            bulbEmission = bulb.sharedMaterial.GetColor(EmissionColorId);
            bulbProperties = new MaterialPropertyBlock();
        }
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed + Time.time * speed, 0f);
        float brightness = Mathf.InverseLerp(0.35f, 0.58f, noise);
        mainLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, brightness);
        if (fillLight != null)
            fillLight.intensity = fillIntensity * brightness;
        if (bulbProperties != null)
        {
            bulb.GetPropertyBlock(bulbProperties);
            bulbProperties.SetColor(EmissionColorId, bulbEmission * brightness);
            bulb.SetPropertyBlock(bulbProperties);
        }
    }
}
