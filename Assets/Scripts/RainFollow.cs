using UnityEngine;

public class RainFollow : MonoBehaviour
{
    [System.Serializable]
    private struct Shelter
    {
        public Transform building;
        public Vector3 center;
        public Vector3 size;
        public float yaw;
    }

    [SerializeField] private Shelter[] shelters;
    private BoxCollider[] shelterVolumes;
    [SerializeField] private AudioSource[] rainAmbience = new AudioSource[0];
    private ParticleSystem[] drops;
    private float[] rates, volumes;

    public void SetDawnProgress(float progress)
    {
        float density = Mathf.Lerp(1f, .75f, progress);
        for (int i = 0; i < drops.Length; i++)
        {
            if (!drops[i]) continue;
            var emission = drops[i].emission;
            emission.rateOverTimeMultiplier = rates[i] * density;
        }
        for (int i = 0; i < rainAmbience.Length; i++)
            if (rainAmbience[i]) rainAmbience[i].volume = volumes[i] * Mathf.Lerp(1f, .85f, progress);
    }

    [Header("Target")]
    public Transform player;

    [Header("Offset")]
    public Vector3 offset = new Vector3(0, 20, 0);

    [Header("Smoothing")]
    public bool smoothFollow = true;
    public float smoothSpeed = 5f;

    private void Awake()
    {
        drops = GetComponentsInChildren<ParticleSystem>(true);
        rates = System.Array.ConvertAll(drops, p => p.emission.rateOverTimeMultiplier);
        volumes = System.Array.ConvertAll(rainAmbience, s => s ? s.volume : 0f);
        if (shelters == null || shelters.Length == 0)
            return;

        shelterVolumes = new BoxCollider[shelters.Length];
        for (int i = 0; i < shelters.Length; i++)
        {
            Shelter shelter = shelters[i];
            if (shelter.building == null)
                continue;

            var room = new GameObject("Защита от дождя") { layer = 2 }; // Ignore Raycast.
            room.transform.SetParent(shelter.building, false);
            room.transform.SetLocalPositionAndRotation(shelter.center, Quaternion.Euler(0f, shelter.yaw, 0f));
            BoxCollider volume = room.AddComponent<BoxCollider>();
            volume.size = shelter.size;
            volume.isTrigger = true;
            shelterVolumes[i] = volume;
        }

        foreach (ParticleSystem system in drops)
        {
            var trigger = system.trigger;
            for (int i = trigger.colliderCount - 1; i >= 0; i--)
                if (trigger.GetCollider(i) == null)
                    trigger.RemoveCollider(i);
            foreach (BoxCollider volume in shelterVolumes)
                if (volume != null)
                    trigger.AddCollider(volume);
            trigger.inside = ParticleSystemOverlapAction.Kill;
            trigger.enter = ParticleSystemOverlapAction.Kill;
            trigger.enabled = true;
        }
    }

    void LateUpdate()
    {
        if (player == null) return;

        Vector3 targetPosition = player.position + offset;

        if (smoothFollow)
        {
            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                smoothSpeed * Time.deltaTime
            );
        }
        else
        {
            transform.position = targetPosition;
        }

        transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
    }

    private void OnDestroy()
    {
        if (shelterVolumes == null)
            return;

        foreach (BoxCollider volume in shelterVolumes)
            if (volume != null)
                Destroy(volume.gameObject);
    }
}
