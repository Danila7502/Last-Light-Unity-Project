using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class MainMenuLighthouseBeam : MonoBehaviour
{
    [Header("Основные настройки")]
    [SerializeField] private bool startsOn;
    [SerializeField] private Shader beamShader;
    [SerializeField] private Transform lampHead;
    [SerializeField] private float degreesPerSecond = 22f;
    [SerializeField] private float reach = 90f;
    [SerializeField] private Color lightColor = new Color(1f, 0.91f, 0.71f);
    [SerializeField] private float visibility = 0.22f;

    [Header("Углы луча (SpotLight)")]
    [SerializeField] private float innerSpotAngle = 9f;
    [SerializeField] private float outerSpotAngle = 19f;

    [Header("Атмосферное мерцание (Главное меню)")]
    [Tooltip("Скорость изменения яркости (меньше = медленнее и плавнее)")]
    [SerializeField] private float flickerSpeed = 1.2f;
    
    [Tooltip("Минимальный множитель яркости (1.0 = без изменений, 0.5 = затухает наполовину)")]
    [SerializeField] private float minFlickerIntensity = 0.65f;
    
    [Tooltip("Максимальный множитель яркости (1.3 = яркие вспышки)")]
    [SerializeField] private float maxFlickerIntensity = 1.35f;

    private Transform rotor;
    private GameObject beam;
    private GameObject backBeam;
    
    // Сохраняем ссылки на источники света для управления яркостью
    private Light frontSpot;
    private Light backSpot;
    private Light lantern;
    
    private Mesh doubleCone;
    private Material fogMaterial;

    // Базовые значения для восстановления
    private float baseSpotIntensity = 25f;
    private float baseLanternIntensity = 4f;
    private float baseVisibility = 0.22f;
    private float flickerTime = 0f;

    private void Awake()
    {
        rotor = new GameObject("Поворотный узел маяка").transform;
        rotor.SetParent(transform, false);
        
        if (lampHead != null)
        {
            Vector3 pivot = lampHead.position;
            Renderer lens = lampHead.GetComponentInChildren<Renderer>();
            if (lens != null)
                pivot.y = lens.bounds.center.y;
            rotor.SetPositionAndRotation(pivot, Quaternion.Euler(0f, lampHead.eulerAngles.y, 0f));
            lampHead.SetParent(rotor, true);
        }
        
        beam = new GameObject("Вращающийся луч");
        beam.transform.SetParent(rotor, false);
        beam.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        // 1. ПЕРЕДНИЙ прожектор
        frontSpot = beam.AddComponent<Light>();
        frontSpot.type = LightType.Spot;
        frontSpot.color = lightColor;
        frontSpot.intensity = baseSpotIntensity;
        frontSpot.range = reach;
        frontSpot.innerSpotAngle = innerSpotAngle;
        frontSpot.spotAngle = outerSpotAngle;
        frontSpot.shadows = LightShadows.None;

        // 2. ЗАДНИЙ прожектор
        backBeam = new GameObject("Задний луч");
        backBeam.transform.SetParent(beam.transform, false);
        backBeam.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        
        backSpot = backBeam.AddComponent<Light>();
        backSpot.type = LightType.Spot;
        backSpot.color = lightColor;
        backSpot.intensity = baseSpotIntensity;
        backSpot.range = reach;
        backSpot.innerSpotAngle = innerSpotAngle;
        backSpot.spotAngle = outerSpotAngle;
        backSpot.shadows = LightShadows.None;

        // Центральный точечный свет
        lantern = rotor.gameObject.AddComponent<Light>();
        lantern.type = LightType.Point;
        lantern.color = lightColor;
        lantern.intensity = baseLanternIntensity;
        lantern.range = 5f;
        lantern.shadows = LightShadows.None;

        if (beamShader != null)
        {
            doubleCone = CreateDoubleCone(reach, outerSpotAngle);
            fogMaterial = new Material(beamShader);
            fogMaterial.SetColor("_Tint", lightColor);
            fogMaterial.SetFloat("_Strength", baseVisibility);
            beam.AddComponent<MeshFilter>().sharedMesh = doubleCone;
            var fog = beam.AddComponent<MeshRenderer>();
            fog.sharedMaterial = fogMaterial;
            fog.shadowCastingMode = ShadowCastingMode.Off;
            fog.receiveShadows = false;
        }

        SetLit(startsOn);
    }

    public void SetLit(bool lit)
    {
        beam.SetActive(lit);
        lantern.enabled = lit;
    }

    private void Update()
    {
        if (beam.activeSelf)
        {
            // 1. Вращение
            rotor.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self);

            // 2. Атмосферное мерцание
            flickerTime += Time.deltaTime * flickerSpeed;
            
            // PerlinNoise дает плавное, органичное и неравномерное изменение (от 0 до 1)
            float noise = Mathf.PerlinNoise(flickerTime, 0f);
            
            // Преобразуем диапазон [0, 1] в диапазон [min, max]
            float multiplier = Mathf.Lerp(minFlickerIntensity, maxFlickerIntensity, noise);

            // Применяем множитель ко всем источникам света
            if (frontSpot != null) frontSpot.intensity = baseSpotIntensity * multiplier;
            if (backSpot != null) backSpot.intensity = baseSpotIntensity * multiplier;
            if (lantern != null) lantern.intensity = baseLanternIntensity * multiplier;

            // Дополнительно мерцаем плотностью тумана (луча) для большего реализма
            if (fogMaterial != null)
            {
                fogMaterial.SetFloat("_Strength", baseVisibility * multiplier);
            }
        }
    }

    private static Mesh CreateDoubleCone(float length, float angleDegrees)
    {
        const int sides = 24;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        
        float halfAngleRad = (angleDegrees * 0.5f) * Mathf.Deg2Rad;
        float maxRadius = length * Mathf.Tan(halfAngleRad);
        float[] radiusMultipliers = { 0.3f, 0.65f, 1.0f };
        
        foreach (float multiplier in radiusMultipliers)
        {
            int start = vertices.Count;
            float currentRadius = maxRadius * multiplier;
            
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                
                vertices.Add(0.2f * direction + Vector3.forward * 0.5f);
                vertices.Add(currentRadius * direction + Vector3.forward * length);
                vertices.Add(0.2f * direction - Vector3.forward * 0.5f);
                vertices.Add(currentRadius * direction - Vector3.forward * length);

                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
            }

            for (int i = 0; i < sides; i++)
            {
                int current = start + i * 4;
                int next = start + ((i + 1) % sides) * 4;

                triangles.Add(current);
                triangles.Add(next);
                triangles.Add(current + 1);
                triangles.Add(next);
                triangles.Add(next + 1);
                triangles.Add(current + 1);

                triangles.Add(current + 2);
                triangles.Add(current + 3);
                triangles.Add(next + 3);
                triangles.Add(current + 2);
                triangles.Add(next + 3);
                triangles.Add(next + 2);
            }
        }

        var mesh = new Mesh { name = "Двусторонний свет в тумане (Menu)" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    private void OnDestroy()
    {
        Destroy(doubleCone);
        Destroy(fogMaterial);
    }
}