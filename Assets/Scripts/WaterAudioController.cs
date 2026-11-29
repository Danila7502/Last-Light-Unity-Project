using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class WaterAudioController : MonoBehaviour
{
    [Header("Звук плавания")]
    public AudioClip swimmingClip;
    public float swimmingVolume = 0.4f;
    
    [Header("Эффект приглушения (опционально)")]
    public bool enableMuffling = true;
    public AudioLowPassFilter lowPassFilter; // Для эффекта "под водой"
    public float cutoffFrequency = 800f;     // Чем ниже, тем более "приглушенно"
    
    [Header("Звуки для приглушения")]
    public AudioSource[] soundsToMuffle; // Музыка, амбиент и т.д.
    public float muffledVolume = 0.2f;   // Громкость приглушенных звуков
    
    private AudioSource audioSource;
    private bool isInWater = false;
    
    // Запоминаем оригинальные громкости
    private float[] originalVolumes;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f; // 2D звук (всегда вокруг игрока)
        
        // Сохраняем оригинальные громкости приглушаемых звуков
        if (soundsToMuffle != null)
        {
            originalVolumes = new float[soundsToMuffle.Length];
            for (int i = 0; i < soundsToMuffle.Length; i++)
            {
                if (soundsToMuffle[i] != null)
                {
                    originalVolumes[i] = soundsToMuffle[i].volume;
                }
            }
        }
    }

    // Вызывается из PlayerDrowning при входе в воду
    public void EnterWater()
    {
        if (isInWater) return;
        isInWater = true;
        
        // Запускаем звук плавания
        if (swimmingClip != null)
        {
            audioSource.clip = swimmingClip;
            audioSource.volume = swimmingVolume;
            audioSource.Play();
        }
        
        // Приглушаем внешние звуки
        if (enableMuffling)
        {
            ApplyMuffling(true);
        }
    }

    // Вызывается из PlayerDrowning при выходе из воды
    public void ExitWater()
    {
        if (!isInWater) return;
        isInWater = false;
        
        // Останавливаем звук плавания
        if (audioSource.isPlaying)
        {
            audioSource.Stop();
        }
        
        // Возвращаем громкость внешним звукам
        if (enableMuffling)
        {
            ApplyMuffling(false);
        }
    }

    void ApplyMuffling(bool muffle)
    {
        // Приглушаем указанные AudioSource
        if (soundsToMuffle != null)
        {
            for (int i = 0; i < soundsToMuffle.Length; i++)
            {
                if (soundsToMuffle[i] != null)
                {
                    float targetVolume = muffle ? muffledVolume : originalVolumes[i];
                    soundsToMuffle[i].volume = targetVolume;
                }
            }
        }
        
        // Добавляем низкочастотный фильтр для эффекта "под водой"
        if (lowPassFilter != null)
        {
            lowPassFilter.enabled = muffle;
            if (muffle)
            {
                lowPassFilter.cutoffFrequency = cutoffFrequency;
            }
        }
    }
}