using UnityEngine;

public sealed class HouseRadio : MonoBehaviour
{
    [SerializeField] GeneratorRepair generator;
    public AudioClip song;
    [Range(0, 1)] public float volume = .55f;
    AudioSource speaker;
    bool Powered => generator && generator.HasPower && !DoorController.isBlackoutActive;

    void Start()
    {
        foreach (var mesh in GetComponentsInChildren<MeshFilter>())
            if (mesh.name == "Radio" && !mesh.GetComponent<Collider>())
                mesh.gameObject.AddComponent<BoxCollider>();

        var action = gameObject.AddComponent<WorldAction>();
        action.Configure(() => Powered ? "E" : "", Toggle);
        speaker = GetComponent<AudioSource>();
        speaker.spatialBlend = 1;
        speaker.minDistance = 1.5f;
        speaker.maxDistance = 12;
        speaker.rolloffMode = AudioRolloffMode.Linear;
    }

    void Toggle()
    {
        if (!Powered || !song) return;
        if (speaker.isPlaying) speaker.Stop();
        else
        {
            speaker.clip = song;
            speaker.volume = volume;
            speaker.Play();
        }
    }

    void Update()
    {
        if (!Powered && speaker.isPlaying) speaker.Stop();
    }
}
