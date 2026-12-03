using UnityEngine;

public class FlickeringLight : MonoBehaviour
{
    [Header("Источник света")]
    [Tooltip("Перетащи сюда компонент Light")]
    [SerializeField] private Light lightSource;

    [Header("Параметры мерцания")]
    [Tooltip("Базовая интенсивность света (когда горит)")]
    public float baseIntensity = 2f;
    
    [Tooltip("Минимальная интенсивность (почти выключена)")]
    public float minIntensity = 0.1f;
    
    [Tooltip("Максимальная интенсивность (вспышка)")]
    public float maxIntensity = 3f;
    
    [Tooltip("Средняя частота мерцания (меньше = чаще)")]
    public float flickerSpeed = 0.1f;
    
    [Tooltip("Вероятность полного выключения (0-1)")]
    [Range(0f, 1f)]
    public float blackoutChance = 0.15f;
    
    [Tooltip("Длительность выключения в секундах")]
    public float blackoutDuration = 0.3f;
    
    [Header("Звук треска (опционально)")]
    public AudioClip crackleSound;
    [Range(0f, 1f)]
    public float crackleVolume = 0.3f;

    private AudioSource audioSource;
    private float nextFlickerTime;
    private bool isBlackout;
    private float blackoutEndTime;

    void Start()
    {
        // Проверяем, назначен ли Light
        if (lightSource == null)
        {
            // Пытаемся найти автоматически
            lightSource = GetComponent<Light>();
        }

        if (lightSource == null)
        {
            Debug.LogError("FlickeringLight: Light не назначен! Перетащи компонент Light в поле lightSource в Inspector.", this);
            enabled = false;
            return;
        }

        if (crackleSound != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 5f;
            audioSource.volume = crackleVolume;
        }

        ScheduleNextFlicker();
    }

    void Update()
    {
        if (lightSource == null) return;

        // Обработка периода выключения
        if (isBlackout)
        {
            if (Time.time >= blackoutEndTime)
            {
                isBlackout = false;
                lightSource.intensity = baseIntensity;
                ScheduleNextFlicker();
            }
            else
            {
                lightSource.intensity = 0f;
            }
            return;
        }

        // Мерцание
        if (Time.time >= nextFlickerTime)
        {
            Flicker();
            ScheduleNextFlicker();
        }
    }

    private void Flicker()
    {
        // Случайное значение интенсивности
        float randomIntensity = Random.Range(minIntensity, maxIntensity);
        lightSource.intensity = randomIntensity;

        // Шанс полного выключения
        if (Random.value < blackoutChance)
        {
            isBlackout = true;
            blackoutEndTime = Time.time + blackoutDuration;
            lightSource.intensity = 0f;
            
            // Звук треска при выключении
            if (audioSource != null && crackleSound != null && Random.value < 0.5f)
            {
                audioSource.PlayOneShot(crackleSound);
            }
        }
    }

    private void ScheduleNextFlicker()
    {
        nextFlickerTime = Time.time + Random.Range(0.05f, flickerSpeed);
    }

    // Публичный метод для включения/выключения (если нужно)
    public void SetEnabled(bool enabled)
    {
        this.enabled = enabled;
        if (lightSource != null)
            lightSource.enabled = enabled;
    }
}