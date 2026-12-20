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
    [SerializeField] private float innerSpotAngle = 9f;   // Внутренний угол (ядро)
    [SerializeField] private float outerSpotAngle = 19f;   // Внешний угол (полная ширина)

    private Transform rotor;
    private GameObject beam;
    private GameObject backBeam;
    private Light lantern;
    private Light spot, backSpot;
    private float fadeRemaining;
    public bool IsFading => fadeRemaining > 0;
    internal Vector3 LanternCenter => rotor.position;
    private const float FadeDuration = 1.8f;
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
        spot = beam.AddComponent<Light>();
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
        backSpot = backBeam.AddComponent<Light>();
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
            doubleCone = LighthouseBeamGeometry.CreateDoubleCone(reach, outerSpotAngle);
            fogMaterial = new Material(beamShader);
            fogMaterial.SetColor("_Tint", lightColor);
            fogMaterial.SetFloat("_Strength", LighthouseBeamGeometry.LayerStrength(visibility));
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
        fadeRemaining = 0;
        rotationScale = 1;
        SetBrightness(lit ? 1f : 0f);
        beam.SetActive(lit);
        lantern.enabled = lit;
    }

    float rotationScale = 1;
    public void Drive(float power)
    {
        fadeRemaining = 0;
        if (!beam.activeSelf) SetLit(true);
        rotationScale = Mathf.Clamp01(power * power);
        SetBrightness(rotationScale * (.88f + .12f * Mathf.PerlinNoise(Time.time * 14, 3)));
    }

    public void FadeOut() => fadeRemaining = FadeDuration;

    private void SetBrightness(float fraction)
    {
        spot.intensity = backSpot.intensity = 25f * fraction;
        lantern.intensity = 4f * fraction;
        if (fogMaterial) fogMaterial.SetFloat("_Strength", LighthouseBeamGeometry.LayerStrength(visibility) * fraction);
    }

    private void Update()
    {
        if (fadeRemaining > 0)
        {
            fadeRemaining -= Time.deltaTime;
            if (fadeRemaining <= 0) SetLit(false);
            else SetBrightness(Mathf.SmoothStep(0, 1, fadeRemaining / FadeDuration));
        }
        if (beam.activeSelf)
            rotor.Rotate(Vector3.up, degreesPerSecond * rotationScale * Time.deltaTime, Space.Self);
    }

    private void OnDestroy()
    {
        Destroy(doubleCone);
        Destroy(fogMaterial);
    }
}


internal static class LighthouseBeamGeometry
{
    private const int BeamLayers = 8;
    // Preserve the combined brightness of the original three additive layers.
    internal static float LayerStrength(float visibility) => visibility * 3f / BeamLayers;

    internal static Mesh CreateDoubleCone(float length, float angleDegrees)
    {
        const int sides = 96;
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        
        float halfAngleRad = (angleDegrees * 0.5f) * Mathf.Deg2Rad;
        float maxRadius = length * Mathf.Tan(halfAngleRad);
        for (int layer = 0; layer < BeamLayers; layer++)
        {
            float multiplier = Mathf.Lerp(.3f, 1f, layer / (BeamLayers - 1f));
            int start = vertices.Count;
            float currentRadius = maxRadius * multiplier;
            float slope = (currentRadius - .2f) / (length - .5f);
            
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var front = (direction - Vector3.forward * slope).normalized;
                var back = (direction + Vector3.forward * slope).normalized;
                normals.Add(front);
                normals.Add(front);
                normals.Add(back);
                normals.Add(back);
                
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

        var mesh = new Mesh { name = "Двусторонний свет в тумане" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.SetNormals(normals);
        return mesh;
    }
}
