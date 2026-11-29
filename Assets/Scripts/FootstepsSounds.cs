using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepSounds : MonoBehaviour
{
    [Header("Настройки")]
    public AudioClip[] footstepClips;
    public float stepInterval = 0.5f;
    public float volume = 0.5f;
    
    [Header("Ссылки")]
    public PlayerMovement playerMovement;
    public PlayerDrowning playerDrowning; // <-- Добавили это
    
    private AudioSource audioSource;
    private float stepTimer = 0f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        // Если мы в воде - шаги НЕ играем вообще
        if (playerDrowning != null && playerDrowning.IsInWater()) 
        {
            stepTimer = 0f; // Сбрасываем таймер, чтобы шаг не сыграл сразу при выходе
            return;
        }

        // Играем шаги только когда игрок двигается и на земле
        if (IsMoving() && playerMovement != null) 
        {
            stepTimer += Time.deltaTime;
            if (stepTimer >= stepInterval)
            {
                PlayFootstep();
                stepTimer = 0f;
            }
        }
        else
        {
            stepTimer = 0f;
        }
    }

    void PlayFootstep()
    {
        if (footstepClips.Length == 0) return;
        
        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(clip, volume);
    }

    bool IsMoving()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        return Mathf.Abs(x) > 0.1f || Mathf.Abs(z) > 0.1f;
    }
}