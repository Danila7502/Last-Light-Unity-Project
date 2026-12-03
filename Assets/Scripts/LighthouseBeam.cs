using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class LighthouseBeam : MonoBehaviour
{
    [SerializeField] private bool startsOn;
    [SerializeField] private Shader beamShader;
    [SerializeField] private Transform lampHead;
    [SerializeField] private float degreesPerSecond = 22f;
    [SerializeField] private float reach = 90f;
    [SerializeField] private Color lightColor = new Color(1f, 0.91f, 0.71f);
    [SerializeField] private float visibility = 0.22f;

    [Header("Углы луча (SpotLight)")]
    [SerializeField] private float innerSpotAngle = 45f;   // Внутренний угол (ядро)
    [SerializeField] private float outerSpotAngle = 90f;   // Внешний угол (полная ширина)

    private Transform rotor;
    private GameObject beam;
    private GameObject backBeam;
    private Light lantern;
    private Mesh doubleCone;
    private Material fogMaterial;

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
        var spot = beam.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = lightColor;
        spot.intensity = 25f;
        spot.range = reach;
        spot.innerSpotAngle = innerSpotAngle;
        spot.spotAngle = outerSpotAngle;
        spot.shadows = LightShadows.None;

        // 2. ЗАДНИЙ прожектор
        backBeam = new GameObject("Задний луч");
        backBeam.transform.SetParent(beam.transform, false);
        backBeam.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var backSpot = backBeam.AddComponent<Light>();
        backSpot.type = LightType.Spot;
        backSpot.color = lightColor;
        backSpot.intensity = 25f;
        backSpot.range = reach;
        backSpot.innerSpotAngle = innerSpotAngle;
        backSpot.spotAngle = outerSpotAngle;
        backSpot.shadows = LightShadows.None;

        // Центральный точечный свет
        lantern = rotor.gameObject.AddComponent<Light>();
        lantern.type = LightType.Point;
        lantern.color = lightColor;
        lantern.intensity = 4f;
        lantern.range = 5f;
        lantern.shadows = LightShadows.None;

        if (beamShader != null)
        {
            // Автоматически рассчитываем ширину меша на основе угла
            doubleCone = CreateDoubleCone(reach, outerSpotAngle);
            fogMaterial = new Material(beamShader);
            fogMaterial.SetColor("_Tint", lightColor);
            fogMaterial.SetFloat("_Strength", visibility);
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
            rotor.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self);
    }

    // === НОВОЕ: Меш с автоматическим расчётом ширины ===
    private static Mesh CreateDoubleCone(float length, float angleDegrees)
    {
        const int sides = 24;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        
        // Рассчитываем радиус конуса на основе угла
        // radius = length * tan(angle / 2)
        float halfAngleRad = (angleDegrees * 0.5f) * Mathf.Deg2Rad;
        float maxRadius = length * Mathf.Tan(halfAngleRad);
        
        // Создаём 3 слоя: внутренний (30%), средний (65%), внешний (100%)
        float[] radiusMultipliers = { 0.3f, 0.65f, 1.0f };
        
        foreach (float multiplier in radiusMultipliers)
        {
            int start = vertices.Count;
            float currentRadius = maxRadius * multiplier;
            
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                
                // ПЕРЕДНЯЯ часть (+Z)
                vertices.Add(0.2f * direction + Vector3.forward * 0.5f);
                vertices.Add(currentRadius * direction + Vector3.forward * length);
                
                // ЗАДНЯЯ часть (-Z)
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

                // ПЕРЕДНЯЯ часть
                triangles.Add(current);
                triangles.Add(next);
                triangles.Add(current + 1);
                triangles.Add(next);
                triangles.Add(next + 1);
                triangles.Add(current + 1);

                // ЗАДНЯЯ часть
                triangles.Add(current + 2);
                triangles.Add(current + 3);
                triangles.Add(next + 3);
                triangles.Add(current + 2);
                triangles.Add(next + 3);
                triangles.Add(next + 2);
            }
        }

        var mesh = new Mesh { name = "Двусторонний свет в тумане" };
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