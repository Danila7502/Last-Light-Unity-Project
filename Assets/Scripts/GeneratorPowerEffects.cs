using UnityEngine;

public class GeneratorPowerEffects : MonoBehaviour
{
    [Header("Звук мотора")]
    public AudioClip motorLoopClip;
    private AudioSource motorAudioSource;

    // Переменные для телевизора
    private Texture2D staticTexture;
    private Color32[] pixels;
    private AudioClip staticClip;
    private Renderer screen;
    private Light screenLight; // Ссылка на лампочку "Свечение экрана"

    private Material screenMaterial;
    private Material originalScreenMaterial;
    private System.Random noise;
    private float nextFrame;

    // === НОВОЕ: Ссылка на источник звука шума (для выключения) ===
    private AudioSource staticAudioSource;
    // ===========================================================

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
            motorAudioSource.loop = true;
            motorAudioSource.spatialBlend = 1f;
            motorAudioSource.volume = 1f;
            motorAudioSource.minDistance = 2f;
            motorAudioSource.maxDistance = 15f;
            motorAudioSource.rolloffMode = AudioRolloffMode.Linear;
            motorAudioSource.Play();
        }
        else
        {
            Debug.LogWarning("Не назначен звук мотора (motorLoopClip) в инспекторе!", this);
        }

        // 2. НАСТРОЙКА ТЕЛЕВИЗОРА
        if (televisionScreen == null || screen || DoorController.isBlackoutActive) return;

        screen = televisionScreen;
        var lamp = new GameObject("Свечение экрана").AddComponent<Light>();
        screenLight = lamp;
        lamp.transform.SetParent(screen.transform, false);
        lamp.type = LightType.Point;
        lamp.color = new Color(0.62f, 0.76f, 1f);
        lamp.range = 2.5f;
        lamp.intensity = 0.65f;

        staticClip = CreateSound(true);
        // === НОВОЕ: Сохраняем ссылку на AudioSource шума ===
        staticAudioSource = PlayLoop(screen.gameObject, staticClip, 0.14f, 4f);
        // ===================================================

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
        if (DoorController.isBlackoutActive || staticTexture == null || Time.time < nextFrame)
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

    // === ИЗМЕНЕНО: возвращает AudioSource вместо void ===
    private static AudioSource PlayLoop(GameObject sourceObject, AudioClip clip, float volume, float range)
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
        return source;
    }

    private void OnDestroy()
    {
        if (screen != null && screenMaterial != null)
            screen.sharedMaterial = originalScreenMaterial;
        Destroy(screenMaterial);
        Destroy(staticTexture);
        Destroy(staticClip);
        if (motorAudioSource != null)
            Destroy(motorAudioSource);
    }

    /// <summary>
    /// Принудительно возвращает материал с шумом на экран телевизора
    /// </summary>
    public void RestoreStaticScreen()
    {
        if (DoorController.isBlackoutActive) return;
        if (screen != null && screenMaterial != null)
        {
            screen.sharedMaterial = screenMaterial;
        }
    }

    /// <summary>
    /// Включает или выключает звук шума на телевизоре
    /// </summary>
    public void SetStaticSoundEnabled(bool enabled)
    {
        if (staticAudioSource != null)
        {
            staticAudioSource.mute = !enabled;
        }
    }

    /// <summary>
    /// Полностью выключает телевизор (чёрный экран без свечения)
    /// </summary>
    public void RestorePower()
    {
        if (screen) screen.SetPropertyBlock(null);
        RestoreStaticScreen();
        if (screenLight) screenLight.enabled = true;
        if (staticAudioSource) { staticAudioSource.mute = false; staticAudioSource.Play(); }
    }

    public void TurnOffTV()
    {
        if (screen != null)
        {
            if (originalScreenMaterial != null)
            {
                screen.sharedMaterial = originalScreenMaterial;
            }
            var off = new MaterialPropertyBlock();
            screen.GetPropertyBlock(off);
            off.SetTexture("_BaseMap", Texture2D.blackTexture);
            off.SetTexture("_EmissionMap", Texture2D.blackTexture);
            off.SetColor("_BaseColor", Color.black);
            off.SetColor("_EmissionColor", Color.black);
            screen.SetPropertyBlock(off);
        }
        
        // Отключаем лампочку "Свечение экрана"
        if (screenLight != null)
        {
            screenLight.enabled = false;
        }
        
        if (staticAudioSource != null)
        {
            staticAudioSource.Stop();
        }
    }
}
