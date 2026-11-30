using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class LighthouseBeam : MonoBehaviour
{
    [SerializeField] private bool startsOn;
    [SerializeField] private Shader beamShader;
    [SerializeField] private Transform lampHead;
    [SerializeField] private float degreesPerSecond = 22f;
    [SerializeField] private float reach = 68f;
    [SerializeField] private Color lightColor = new Color(1f, 0.91f, 0.71f);
    [SerializeField] private float visibility = 0.22f;

    private Transform rotor;
    private GameObject beam;
    private GameObject backBeam;   // НОВОЕ: отдельный объект для заднего луча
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

        // 1. ПЕРЕДНИЙ прожектор (на самом объекте beam)
        var spot = beam.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = lightColor;
        spot.intensity = 18f;
        spot.range = reach;
        spot.innerSpotAngle = 9f;
        spot.spotAngle = 19f;
        spot.shadows = LightShadows.None;

        // 2. ЗАДНИЙ прожектор (НОВОЕ: на отдельном дочернем объекте, повёрнутом на 180°)
        backBeam = new GameObject("Задний луч");
        backBeam.transform.SetParent(beam.transform, false);
        backBeam.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var backSpot = backBeam.AddComponent<Light>();
        backSpot.type = LightType.Spot;
        backSpot.color = lightColor;
        backSpot.intensity = 18f;
        backSpot.range = reach;
        backSpot.innerSpotAngle = 9f;
        backSpot.spotAngle = 19f;
        backSpot.shadows = LightShadows.None;

        // Центральный точечный свет (сама лампа)
        lantern = rotor.gameObject.AddComponent<Light>();
        lantern.type = LightType.Point;
        lantern.color = lightColor;
        lantern.intensity = 4f;
        lantern.range = 5f;
        lantern.shadows = LightShadows.None;

        if (beamShader != null)
        {
            // Двусторонний меш для видимости луча в тумане
            doubleCone = CreateDoubleCone(reach);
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
        // beam.SetActive отключает ВСЕХ дочерних объектов, включая backBeam
        beam.SetActive(lit);
        lantern.enabled = lit;
    }

    private void Update()
    {
        if (beam.activeSelf)
            rotor.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self);
    }

    private static Mesh CreateDoubleCone(float length)
    {
        const int sides = 24;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        float[] radii = { 0.035f, 0.065f, 0.095f };
        
        foreach (float spread in radii)
        {
            int start = vertices.Count;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                
                // Вершины для ПЕРЕДНЕЙ части (+Z)
                vertices.Add(0.2f * direction + Vector3.forward * 0.5f);
                vertices.Add(length * spread * direction + Vector3.forward * length);
                
                // Вершины для ЗАДНЕЙ части (-Z)
                vertices.Add(0.2f * direction - Vector3.forward * 0.5f);
                vertices.Add(length * spread * direction - Vector3.forward * length);

                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
            }

            for (int i = 0; i < sides; i++)
            {
                int current = start + i * 4;
                int next = start + ((i + 1) % sides) * 4;

                // --- Треугольники для ПЕРЕДНЕЙ части (+Z) ---
                triangles.Add(current);
                triangles.Add(next);
                triangles.Add(current + 1);
                
                triangles.Add(next);
                triangles.Add(next + 1);
                triangles.Add(current + 1);

                // --- Треугольники для ЗАДНЕЙ части (-Z) ---
                // Порядок инвертирован, чтобы нормали смотрели наружу (в сторону -Z)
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