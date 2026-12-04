using UnityEngine;

public class GeneratorPowerEffects : MonoBehaviour
{
    [Header("Звук мотора")]
    public AudioClip motorLoopClip; // <-- Сюда перетащишь готовый звук мотора
    private AudioSource motorAudioSource;

    // Переменные для телевизора (оставляем как было)
    private Texture2D staticTexture;
    private Color32[] pixels;
    private AudioClip staticClip;
    private Renderer screen;
    private Material screenMaterial;
    private Material originalScreenMaterial;
    private System.Random noise;
    private float nextFrame;

    public void Activate(Transform motorTransform, Renderer televisionScreen)
    {
        // 1. НАСТРОЙКА ЗВУКА МОТОРА
        if (motorAudioSource == null)
        {
            motorAudioSource = motorTransform.gameObject.AddComponent<AudioSource>();
        }

        if (motorLoopClip != null)
        {
            motorAudioSource.clip = motorLoopClip;
            motorAudioSource.loop = true;               // Зацикливаем
            motorAudioSource.spatialBlend = 1f;         // 3D звук (слышно только рядом)
            motorAudioSource.volume = 1f;             // Громкость (можешь поменять от 0.1 до 1.0)
            motorAudioSource.minDistance = 2f;          // Максимальная громкость в этих пределах
            motorAudioSource.maxDistance = 15f;         // За этой дистанцией звука не будет
            motorAudioSource.rolloffMode = AudioRolloffMode.Linear;
            motorAudioSource.Play();
        }
        else
        {
            Debug.LogWarning("Не назначен звук мотора (motorLoopClip) в инспекторе!", this);
        }

        // 2. НАСТРОЙКА ТЕЛЕВИЗОРА (оставляем твой оригинальный код)
        if (televisionScreen == null) return;

        screen = televisionScreen;
        var lamp = new GameObject("Свечение экрана").AddComponent<Light>();
        lamp.transform.SetParent(screen.transform, false);
        lamp.type = LightType.Point;
        lamp.color = new Color(0.62f, 0.76f, 1f);
        lamp.range = 2.5f;
        lamp.intensity = 0.65f;

        staticClip = CreateSound(true); // Оставляем шум телевизора, если он работал
        PlayLoop(screen.gameObject, staticClip, 0.14f, 4f);
        
        originalScreenMaterial = screen.sharedMaterial;
        if (originalScreenMaterial == null) return;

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

    // Метод CreateSound оставляем ТОЛЬКО для шума телевизора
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
        Destroy(staticClip);
        // Удаляем источник звука мотора при уничтожении объекта
        if (motorAudioSource != null)
            Destroy(motorAudioSource);
    }

    /// <summary>
    /// Принудительно возвращает материал с шумом на экран телевизора
    /// </summary>
    public void RestoreStaticScreen()
    {
        if (screen != null && screenMaterial != null)
        {
            screen.sharedMaterial = screenMaterial;
        }
    }
}