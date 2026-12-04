using UnityEngine;

public class Flicker : MonoBehaviour
{
    [Header("Параметры мерцания")]
    public float minIntensity = 1f;
    public float maxIntensity = 2f;
    public float speed = 5f;

    [Header("Параметры поломки (выключения)")]
    [Tooltip("Вероятность выключения (от 0 до 1). 0.2 = 20% шанс при каждой проверке")]
    [Range(0f, 1f)]
    public float blackoutChance = 0.2f;
    
    [Tooltip("Сколько секунд фонарь будет полностью выключен")]
    public float blackoutDuration = 1f;
    
    [Tooltip("Материал выключенного фонаря")]
    public Material offMaterial;

    private Light[] lights;          // Массив для всех ламп внутри (Point и Spot)
    private Renderer rend;           // Рендер родительского объекта
    private Material originalMaterial;
    private float seed;
    
    private bool isBlackout = false;
    private float blackoutTimer = 0f;
    private float nextCheckTime = 0f;

    void Start()
    {
        // 1. Находим ВСЕ источники света в этом объекте и его детях
        lights = GetComponentsInChildren<Light>();
        
        // 2. Находим рендерер именно на этом (родительском) объекте
        rend = GetComponent<Renderer>();
        
        if (rend != null)
        {
            originalMaterial = rend.sharedMaterial;
        }
        
        seed = Random.Range(0f, 1000f);
        // Первая проверка на поломку произойдет через 2-5 секунд после старта
        nextCheckTime = Time.time + Random.Range(2f, 5f); 
    }

    void Update()
    {
        // Если фонарь сейчас в состоянии "поломки"
        if (isBlackout)
        {
            blackoutTimer -= Time.deltaTime;
            
            if (blackoutTimer <= 0f)
            {
                // Время вышло, включаем фонарь обратно
                isBlackout = false;
                
                // Включаем все найденные лампы
                foreach (Light l in lights)
                {
                    if (l != null) l.enabled = true;
                }
                
                // Возвращаем оригинальный материал
                if (rend != null && originalMaterial != null)
                {
                    rend.sharedMaterial = originalMaterial;
                }
                
                // Планируем следующую проверку через случайное время (от 3 до 8 секунд)
                nextCheckTime = Time.time + Random.Range(3f, 8f);
            }
            return; // Пропускаем обычное мерцание, пока фонарь выключен
        }

        // === ОБЫЧНОЕ МЕРЦАНИЕ ===
        float noise = Mathf.PerlinNoise(seed + Time.time * speed, 0f);
        float currentIntensity = Mathf.Lerp(minIntensity, maxIntensity, noise);

        // Применяем текущую интенсивность ко ВСЕМ найденным лампам (и Point, и Spot)
        foreach (Light l in lights)
        {
            if (l != null)
            {
                l.intensity = currentIntensity;
            }
        }

        // === ПРОВЕРКА НА СЛУЧАЙНОЕ ВЫКЛЮЧЕНИЕ ===
        if (Time.time >= nextCheckTime)
        {
            if (Random.value < blackoutChance)
            {
                StartBlackout();
            }
            // Если не выключился, планируем следующую проверку
            nextCheckTime = Time.time + Random.Range(3f, 8f);
        }
    }

    private void StartBlackout()
    {
        isBlackout = true;
        blackoutTimer = blackoutDuration;
        
        // Полностью отключаем ВСЕ источники света
        foreach (Light l in lights)
        {
            if (l != null) l.enabled = false;
        }
        
        // Меняем материал на выключенный
        if (rend != null && offMaterial != null)
        {
            rend.sharedMaterial = offMaterial;
        }
    }
}