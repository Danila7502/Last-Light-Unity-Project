using UnityEngine;

public class Guitar : MonoBehaviour
{
    [Header("Звуки гитары")]
    [Tooltip("Перетащи сюда 4 звука (аккорда) в нужном порядке")]
    public AudioClip[] sounds = new AudioClip[4];

    [Header("Настройки")]
    [Tooltip("Громкость воспроизведения")]
    [Range(0f, 1f)]
    public float volume = 0.8f;

    private AudioSource audioSource;
    private int currentIndex = 0;

    void Start()
    {
        // Создаём AudioSource прямо на объекте гитары
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        // Настраиваем как 3D-звук (слышно, откуда идёт)
        audioSource.spatialBlend = 1f;
        audioSource.playOnAwake = false;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 10f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
    }

    /// <summary>
    /// Вызывается при нажатии E на гитаре
    /// </summary>
    public void OnInteract()
    {
        // Проверка: есть ли вообще звуки и назначены ли они
        if (sounds == null || sounds.Length == 0)
        {
            Debug.LogWarning("Guitar: Звуки не назначены!", this);
            return;
        }

        AudioClip currentSound = sounds[currentIndex];
        
        if (currentSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(currentSound, volume);
        }
        else
        {
            Debug.LogWarning($"Guitar: Звук #{currentIndex + 1} не назначен!", this);
        }

        // Переходим к следующему звуку
        currentIndex++;

        // Если дошли до конца — сбрасываем счётчик
        if (currentIndex >= sounds.Length)
        {
            currentIndex = 0;
        }
    }

    /// <summary>
    /// Текст подсказки при наведении
    /// </summary>
    public string GetPrompt()
    {
        return "E";
    }
}