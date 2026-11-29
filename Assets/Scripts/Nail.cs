using UnityEngine;

public class Nail : MonoBehaviour
{
    public BoardedDoor owner;
    public bool isPulled = false;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip popSound;       // Звук "чпок" при выдирании
    public AudioClip pryingSound;    // Звук скрежета/усилия (зацикленный)

    void Awake()
    {
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        // Настраиваем 3D-звук, чтобы было слышно, откуда идет скрежет
        audioSource.spatialBlend = 1f; 
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;
    }

    // Вызывается из PlayerInteraction, пока игрок держит E
    public void PlayPryingSound()
    {
        if (isPulled) return;

        if (audioSource != null && pryingSound != null)
        {
            // Если звук еще не играет, запускаем его в цикле
            if (!audioSource.isPlaying)
            {
                audioSource.clip = pryingSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }
    }

    // Вызывается, когда игрок отпустил E или гвоздь выдернут
    public void StopPryingSound()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    public void Pull()
    {
        if (isPulled) return;
        isPulled = true;

        // 1. Останавливаем скрежет
        StopPryingSound();

        // 2. Играем звук успешного выдирания
        if (audioSource != null && popSound != null)
        {
            audioSource.loop = false; // Убеждаемся, что чпок не зациклился
            audioSource.PlayOneShot(popSound);
        }

        // 3. Сообщаем двери и скрываем гвоздь
        owner?.OnNailPulled(this);
        gameObject.SetActive(false);
    }
}