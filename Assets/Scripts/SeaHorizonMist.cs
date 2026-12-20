using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshRenderer))]
public sealed class SeaHorizonMist : MonoBehaviour
{
    [SerializeField] Shader mistShader;
    [Range(.12f, .4f)] public float startFraction = .19f;
    [Range(.4f, 1.8f)] public float height = 1f;
    [Range(0, 2)] public float driftSpeed = 1f;
    [Range(0, 1)] public float lowMist = .46f;
    [Range(.3f, 1.5f)] public float brightness = .88f;

    Mesh mesh;
    Material material;
    MeshRenderer mist;

    void Start()
    {
        if (!mistShader) return;
        Bounds water = GetComponent<MeshRenderer>().bounds;
        float radius = Mathf.Min(water.extents.x, water.extents.z);
        var obj = new GameObject("Sea Horizon Mist", typeof(MeshFilter), typeof(MeshRenderer));
        obj.transform.SetParent(transform, false);
        obj.transform.position = water.center;
        Vector3 scale = transform.lossyScale;
        obj.transform.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
        mesh = BuildBanks(radius);
        obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        material = new Material(mistShader);
        mist = obj.GetComponent<MeshRenderer>();
        mist.sharedMaterial = material;
        mist.shadowCastingMode = ShadowCastingMode.Off;
        mist.receiveShadows = false;
        mist.allowOcclusionWhenDynamic = false;
        ApplySettings();
    }

    void ApplySettings()
    {
        material.SetVector("_MistSettings", new Vector4(startFraction, height, driftSpeed, lowMist));
        material.SetFloat("_Brightness", brightness);
    }

#if UNITY_EDITOR
    void Update()
    {
        if (material) ApplySettings();
    }
#endif

    // Each bank rises from a wide horizontal skirt into a soft vertical falloff.
    // Draw the farthest first so the foreground wisps blend over the solid horizon.
    static Mesh BuildBanks(float radius)
    {
        const int sides = 128;
        var vertices = new Vector3[3 * sides * 3];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[3 * sides * 12];
        int cursor = 0;
        for (int layer = 0; layer < 3; layer++)
        {
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                int first = (layer * sides + i) * 3;
                int next = (layer * sides + (i + 1) % sides) * 3;
                for (int row = 0; row < 3; row++)
                {
                    vertices[first + row] = radial * radius;
                    uv[first + row] = new Vector2(row, layer);
                }
                for (int row = 0; row < 2; row++)
                {
                    int a = first + row, b = next + row;
                    triangles[cursor++] = a;
                    triangles[cursor++] = b;
                    triangles[cursor++] = a + 1;
                    triangles[cursor++] = a + 1;
                    triangles[cursor++] = b;
                    triangles[cursor++] = b + 1;
                }
            }
        }
        return new Mesh {
            name = "Sea mist banks", vertices = vertices, uv = uv, triangles = triangles,
            bounds = new Bounds(Vector3.up * 150, new Vector3(radius * 2, 310, radius * 2))
        };
    }

    void OnDisable() { if (mist) mist.enabled = false; }
    void OnEnable() { if (mist) mist.enabled = true; }

    void OnDestroy()
    {
        if (mist) Destroy(mist.gameObject);
        if (material) Destroy(material);
        if (mesh) Destroy(mesh);
    }
}
