using UnityEngine;
using System.Collections;

public sealed class WindowHaunting : MonoBehaviour
{
    [SerializeField] Camera playerCamera;
    [SerializeField] Shader silhouette;
    [SerializeField] Transform lighthouse;
    [Range(.05f, 1)] public float soundAfterFire = .3f;
    [Range(.1f, 1)] public float shadowAfterFire = .82f;
    readonly System.Collections.Generic.List<Bounds> windows = new();
    float relief;
    [Tooltip("Additional window centres outside the glass")]
    [SerializeField] Transform[] extraWindows;
    [Header("Looping ambience")]
    [SerializeField] AudioClip drone;
    [SerializeField] AudioClip pressure;
    [Header("Mono sounds at the window")]
    [SerializeField] AudioClip[] knocks;
    [SerializeField] AudioClip scrape;
    [Range(0, 1)] public float volume = .55f;

    AudioSource bed, pulse;
    readonly System.Collections.Generic.List<Watcher> watchers = new();
    sealed class Watcher
    {
        public Transform figure;
        public Material ink;
        public AudioSource glass;
        public float opacity;
    }
    Mesh quad;

    bool searching, fireLit;
    [Range(0, 1)] public float shadowOpacity = .3f;
    float elapsed, fade;

    bool preview;

#if UNITY_EDITOR
    [ContextMenu("Preview windows in Play Mode")]
    void Preview()
    {
        if (!Application.isPlaying || bed) return;
        Begin();
        preview = true;
        StartCoroutine(StopPreview());
    }

    IEnumerator StopPreview()
    {
        yield return new WaitForSeconds(30);
        if (!preview) yield break;
        StopAllCoroutines();
        foreach (var watcher in watchers)
        {
            Destroy(watcher.figure.gameObject);
            Destroy(watcher.glass.gameObject);
        }
        ReleaseGraphics();
        Destroy(bed.gameObject);
        Destroy(pulse.gameObject);

        bed = null;
        preview = false;
        elapsed = fade = 0;
    }
#endif

    public void Begin()
    {
        preview = false;
        if (bed != null) return;
        CollectWindows();
        bed = Source(drone, true);
        pulse = Source(pressure, true);
        quad = new Mesh {
            vertices = new[] {new Vector3(-1,-1), new Vector3(-1,1), new Vector3(1,1), new Vector3(1,-1)},
            triangles = new[] {0,1,2,0,2,3}
        };
        for (int i = 0; i < windows.Count; i++)
            CreateWatcher(i);
    }

    void CreateWatcher(int index)
    {
        var body = new GameObject($"Watcher {index + 1}", typeof(MeshFilter), typeof(MeshRenderer));
        body.transform.SetParent(transform, false);
        body.GetComponent<MeshFilter>().sharedMesh = quad;
        var ink = new Material(silhouette);
        var renderer = body.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = ink;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        body.SetActive(false);
        var watcher = new Watcher { figure = body.transform, ink = ink, glass = Source(null, false) };
        watcher.glass.transform.position = windows[index].center;
        watchers.Add(watcher);
        StartCoroutine(Visits(index, watcher));
    }

    AudioSource Source(AudioClip clip, bool loop)
    {
        var source = new GameObject(loop ? "Ambience" : "Glass").AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.loop = loop;
        source.volume = 0;
        source.spatialBlend = loop ? 0 : 1;
        source.dopplerLevel = 0;
        source.minDistance = 3;
        source.maxDistance = 16;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.clip = clip;
        if (clip) source.Play();
        return source;
    }

    public void Intensify() => searching = true;

    public void OnFireLit() => fireLit = true;

    public float tension;
    public void DoorNoise(AudioSource source)
    {
        AudioClip clip = scrape;
        if (knocks.Length > 0 && Random.value < .72f) clip = knocks[Random.Range(0, knocks.Length)];
        if (source && clip) source.PlayOneShot(clip, volume * tension);
    }
    public bool banished;
    public float Fog => bed && !preview && !banished ? Mathf.Lerp(Mathf.Clamp01(elapsed / 16), .24f, relief) : 0;
    public float FogRelief => relief;
    void Update()
    {
        if (!bed) return;
        elapsed += Time.deltaTime;
        fade = Mathf.MoveTowards(fade, banished ? 0 : 1, Time.deltaTime / 3);
        if (fireLit) relief = Mathf.MoveTowards(relief, 1, Time.deltaTime / 3);
        float gain = volume * fade * Mathf.Lerp(1, soundAfterFire, relief * (1 - tension));
        bed.volume = gain * .52f;
        pulse.volume = gain * .58f * Mathf.InverseLerp(6, 55, elapsed + (searching ? 18 : 0));
        float strength = shadowOpacity * Mathf.Lerp(1, shadowAfterFire, relief);
        foreach (var watcher in watchers)
        {
            watcher.glass.volume = gain;
            watcher.ink.SetFloat("_Opacity", strength * watcher.opacity);
        }
    }

    // Local centres and pane sizes from lighthouse.blend, in Unity axes.
    static readonly (string name, Vector3 center, Vector3 size)[] Panes = {
        ("Plane",     new(.18f,4.30f,6.44f), new(.01f,1.10f,1.20f)),
        ("Plane.003", new(5.96f,4.30f,7.08f), new(.01f,1.10f,1.21f)),
        ("Plane.004", new(3.08f,4.30f,8.38f), new(1.85f,1.10f,.01f)),
        ("Plane.005", new(7.28f,4.30f,3.20f), new(.01f,1.10f,1.85f)),
    };

    void CollectWindows()
    {
        windows.Clear();
        if (lighthouse)
        {
            var meshes = lighthouse.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var pane in Panes)
            {
                Bounds bounds = new(lighthouse.TransformPoint(pane.center),
                    Vector3.Scale(pane.size, lighthouse.lossyScale));
                foreach (var mesh in meshes)
                {
                    if (mesh.name != pane.name || mesh.bounds.size.y < .3f) continue;
                    bounds = mesh.bounds;
                    break;
                }
                windows.Add(bounds);
            }
        }
        foreach (var point in extraWindows)
            if (point) windows.Add(new Bounds(point.position, new Vector3(1.4f,1.2f,.01f)));
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) CollectWindows();
        Gizmos.color = Color.cyan;
        foreach (var pane in windows)
        {
            Gizmos.DrawWireCube(pane.center, pane.size);
            Gizmos.DrawSphere(pane.center, .055f);
        }
    }

    static bool InView(Camera cam, Bounds pane, float margin)
    {
        if (!cam || !cam.isActiveAndEnabled) return false;
        Vector3 delta = pane.center - cam.transform.position;
        Vector3 view = cam.WorldToViewportPoint(pane.center);
        if (view.z < .25f || delta.magnitude > 14 || Mathf.Abs(delta.y) > 3.2f ||
            view.x < -margin || view.x > 1 + margin || view.y < -margin || view.y > 1 + margin)
            return false;
        return !Physics.Raycast(cam.transform.position, delta.normalized, delta.magnitude - .24f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    static bool LookingAtGlass(Camera cam, Bounds pane)
    {
        return pane.IntersectRay(cam.ViewportPointToRay(new Vector3(.5f, .5f, 0)));
    }

    IEnumerator Visits(int index, Watcher watcher)
    {
        var pane = windows[index];
        var figure = watcher.figure;
        var glass = watcher.glass;
        var ink = watcher.ink;
        bool visited = false;
        bool armed = true;
        float away = 0, near = 0, readyAt = 1;
        while (true)
        {
            yield return null;
            if (banished) yield break;
            Camera cam = playerCamera ? playerCamera : Camera.main;
            if (!armed)
            {
                // A wider exit zone prevents repeated visits when the camera jitters at the edge.
                away = InView(cam, pane, .08f) ? 0 : away + Time.deltaTime;
                if (away >= .6f) armed = true;
                continue;
            }
            if (elapsed < readyAt || !InView(cam, pane, 0) || LookingAtGlass(cam, pane))
            {
                near = 0;
                continue;
            }
            near += Time.deltaTime;
            if (near < .18f) continue;
            near = away = 0;
            armed = false;
            bool alongX = pane.size.x > pane.size.z;
            Vector3 normal = alongX ? Vector3.forward : Vector3.right;
            if (Vector3.Dot(normal, cam.transform.position - pane.center) < 0) normal = -normal;
            float width = Mathf.Max(pane.size.x, pane.size.z);
            float depth = Mathf.Min(pane.extents.x, pane.extents.z);
            // Draw just inside the glass so an opaque or reflective material cannot hide the face.
            figure.SetPositionAndRotation(pane.center + normal * (depth + .018f), Quaternion.LookRotation(normal));
            figure.localScale = new Vector3(width, pane.size.y, 1) * .5f;

            if (knocks.Length > 0)
            {
                var clip = knocks[Random.Range(0, knocks.Length)];
                if (clip) glass.PlayOneShot(clip);
            }
            bool linger = !fireLit && (searching || visited);
            visited = true;
            float direction = Random.value < .5f ? -1 : 1;
            int shape = Random.Range(0, 3);
            bool dissolve = Random.value < .45f;
            float duration = linger ? 6f : 4.5f;
            const float fadeOut = 1.55f;

            watcher.opacity = 0;
            ink.SetFloat("_Opacity", 0);
            figure.gameObject.SetActive(true);
            for (float t = 0; t < duration && cam; t += Time.deltaTime)
            {
                float enter = Mathf.SmoothStep(0, 1, t / 1.35f);
                float leave = Mathf.SmoothStep(0, 1, 1 - (duration - t) / fadeOut);
                // Keep motion independent of the player's distance and the shortened gaze timer.
                float offset = dissolve ? .055f : linger ? .14f * (1 - enter - leave)
                    : Mathf.SmoothStep(.29f, -.29f, t / 4.5f);
                ink.SetVector("_Pane", new Vector4(width / pane.size.y, direction * offset,
                    0, shape));
                watcher.opacity = enter * (1 - leave);
                if (LookingAtGlass(cam, pane))
                {
                    // Freeze the current pose and fade from its actual brightness, even mid-entry.
                    float initial = watcher.opacity;
                    if (scrape && initial > .3f) glass.PlayOneShot(scrape);
                    const float gazeFadeDuration = 2.5f;
                    for (float f = 0; f < gazeFadeDuration; f += Time.deltaTime)
                    {
                        watcher.opacity = Mathf.SmoothStep(initial, 0, f / gazeFadeDuration);
                        yield return null;
                    }
                    break;
                }
                yield return null;
            }
            watcher.opacity = 0;
            figure.gameObject.SetActive(false);
            readyAt = elapsed + (preview ? .5f : fireLit ? Random.Range(15f, 24f) :
                Random.Range(6f, 10f) - 3 * Mathf.Clamp01(elapsed / 65));
        }
    }

    void ReleaseGraphics()
    {
        foreach (var watcher in watchers)
            if (watcher.ink) Destroy(watcher.ink);
        watchers.Clear();
        if (quad) Destroy(quad);
        quad = null;
    }

    void OnDestroy() => ReleaseGraphics();
}
