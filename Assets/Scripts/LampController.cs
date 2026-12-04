using UnityEngine;

public class LampController : MonoBehaviour
{
    [Header("Настройки лампы")]
    [Tooltip("Материал выключенной лампы. Если пусто — управляем только Light.")]
    public Material offMaterial;
    
    [Tooltip("Если true, управлять через эмиссию (для домашних ламп)")]
    public bool useEmission = false;
    
    [Tooltip("Если true, управлять только Light компонентом (не трогать материал)")]
    public bool lightOnly = false;
    
    [Tooltip("Начальное состояние при старте игры")]
    public bool startsOn = false;

    private Renderer[] renderers;
    private Material[] originalMaterials;
    private Color[] originalEmissionColors;
    private Light[] lights;
    private bool isOn;

    void Start()
    {
        lights = GetComponentsInChildren<Light>();
        renderers = GetComponentsInChildren<Renderer>();

        if (renderers != null && renderers.Length > 0 && !lightOnly)
        {
            originalMaterials = new Material[renderers.Length];
            originalEmissionColors = new Color[renderers.Length];
            
            for (int i = 0; i < renderers.Length; i++)
            {
                originalMaterials[i] = renderers[i].sharedMaterial;
                originalEmissionColors[i] = renderers[i].sharedMaterial.GetColor("_EmissionColor");
            }
        }

        // Инициализируем isOn в противоположном состоянии, 
        // чтобы первый вызов SetPower(startsOn) гарантированно сработал
        isOn = !startsOn;

        SetPower(startsOn);
    }

    public void SetPower(bool enabled)
    {
        if (isOn == enabled) return;
        isOn = enabled;

        // 1. Включаем/выключаем ВСЕ найденные источники света
        if (lights != null)
        {
            foreach (Light light in lights)
            {
                if (light != null) light.enabled = enabled;
            }
        }

        // 2. Если lightOnly = true, больше ничего не делаем
        if (lightOnly)
        {
            return;
        }

        // 3. Меняем визуал (материал или эмиссию)
        if (renderers == null || renderers.Length == 0) 
        {
            return;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null) continue;

            if (useEmission || offMaterial == null)
            {
                if (enabled)
                {
                    renderer.sharedMaterial.SetColor("_EmissionColor", originalEmissionColors[i]);
                    renderer.sharedMaterial.EnableKeyword("_EMISSION");
                }
                else
                {
                    renderer.sharedMaterial.SetColor("_EmissionColor", Color.black);
                    renderer.sharedMaterial.DisableKeyword("_EMISSION");
                }
            }
            else
            {
                Material targetMat = enabled ? originalMaterials[i] : offMaterial;
                renderer.sharedMaterial = targetMat;
            }
        }
    }

    public bool IsOn => isOn;
}