using UnityEngine;

[RequireComponent(typeof(Light))]
public class Flicker : MonoBehaviour
{
    public float minIntensity = 1f;
    public float maxIntensity = 2f;
    public float speed = 5f;

    private Light l;
    private float seed;

    void Start()
    {
        l = GetComponent<Light>();
        seed = Random.Range(0f, 1000f);
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed + Time.time * speed, 0f);
        l.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
    }
}