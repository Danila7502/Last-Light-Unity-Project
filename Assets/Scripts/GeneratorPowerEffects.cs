using UnityEngine;

public class GeneratorPowerEffects : MonoBehaviour
{
    private Texture2D staticTexture;
    private Color32[] pixels;
    private AudioClip motorClip;
    private AudioClip staticClip;
    private Renderer screen;
    private Material screenMaterial;
    private Material originalScreenMaterial;
    private System.Random noise;
    private float nextFrame;

    public void Activate(Transform motor, Renderer televisionScreen)
    {
        if (motorClip != null)
            return;

        motorClip = CreateSound(false);
        PlayLoop(motor.gameObject, motorClip, 0.35f, 9f);
        if (televisionScreen == null)
            return;

        screen = televisionScreen;
        var lamp = new GameObject("Свечение экрана").AddComponent<Light>();
        lamp.transform.SetParent(screen.transform, false);
        lamp.type = LightType.Point;
        lamp.color = new Color(0.62f, 0.76f, 1f);
        lamp.range = 2.5f;
        lamp.intensity = 0.65f;

        staticClip = CreateSound(true);
        PlayLoop(screen.gameObject, staticClip, 0.14f, 4f);
        originalScreenMaterial = screen.sharedMaterial;
        if (originalScreenMaterial == null)
            return;

        staticTexture = new Texture2D(64, 48, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        pixels = new Color32[64 * 48];
        noise = new System.Random(3316);
        screenMaterial = new Material(originalScreenMaterial);
        screenMaterial.SetTexture("_BaseMap", staticTexture);
        screenMaterial.SetColor("_BaseColor", new Color(0.52f, 0.64f, 0.78f));
        screenMaterial.SetTexture("_EmissionMap", staticTexture);
        screenMaterial.SetColor("_EmissionColor", new Color(0.45f, 0.58f, 0.71f));
        screenMaterial.EnableKeyword("_EMISSION");
        screen.sharedMaterial = screenMaterial;
        Update();
    }

    private void Update()
    {
        if (staticTexture == null || Time.time < nextFrame)
            return;

        nextFrame = Time.time + 0.075f;
        for (int i = 0; i < pixels.Length; i++)
        {
            byte shade = (byte)noise.Next(32, i / 64 % 3 == 0 ? 143 : 232);
            pixels[i] = new Color32(shade, shade, shade, 255);
        }
        staticTexture.SetPixels32(pixels);
        staticTexture.Apply(false);
    }

    private static AudioClip CreateSound(bool hiss)
    {
        const int sampleRate = 22050;
        var random = new System.Random(774);
        var samples = new float[sampleRate * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = 2f * Mathf.PI * i / sampleRate;
            samples[i] = hiss
                ? ((float)random.NextDouble() - 0.5f) * 0.36f
                : (0.21f * Mathf.Sin(48f * t) + 0.10f * Mathf.Sin(96f * t) +
                    0.065f * Mathf.Sin(144f * t)) * (0.82f + 0.18f * Mathf.Sin(5.5f * t));
        }
        var clip = AudioClip.Create(hiss ? "Шум телевизора" : "Гул генератора",
            samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static void PlayLoop(GameObject sourceObject, AudioClip clip, float volume, float range)
    {
        var source = sourceObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.spatialBlend = 1f;
        source.volume = volume;
        source.minDistance = 0.65f;
        source.maxDistance = range;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.Play();
    }

    private void OnDestroy()
    {
        if (screen != null && screenMaterial != null)
            screen.sharedMaterial = originalScreenMaterial;
        Destroy(screenMaterial);
        Destroy(staticTexture);
        Destroy(motorClip);
        Destroy(staticClip);
    }
}
