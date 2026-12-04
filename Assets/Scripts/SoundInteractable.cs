using UnityEngine;

public class SoundInteractable : MonoBehaviour
{
    [Header("Звук")]
    [Tooltip("Перетащи сюда звук, который будет проигрываться")]
    public AudioClip sound;

    [Header("Настройки")]
    [Range(0f, 1f)]
    public float volume = 0.8f;

    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        audioSource.spatialBlend = 1f;
        audioSource.playOnAwake = false;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 10f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
    }

    public void OnInteract()
    {
        if (sound != null && audioSource != null)
        {
            audioSource.PlayOneShot(sound, volume);
        }
    }

    public string GetPrompt()
    {
        return "E";
    }
}