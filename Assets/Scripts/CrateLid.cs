using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class CrateLid : MonoBehaviour
{
    [Header("Настройки")]
    public bool isUnlocked = false;
    public Vector3 openRotation = new Vector3(-120f, 0f, 0f);
    public float openSpeed = 100f;

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip openSound; // 4. Звук открытия ящика (скрип дерева/металла)

    [Header("Связи")]
    public Transform hingePoint; 

    private Quaternion targetRotation;
    private bool isOpening = false;

    void Start()
    {
        if (hingePoint == null) hingePoint = transform;
        targetRotation = Quaternion.Euler(openRotation);

        // Настройка звука
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.spatialBlend = 1f; // 3D звук
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;
    }

    void Update()
    {
        if (isOpening)
        {
            hingePoint.localRotation = Quaternion.RotateTowards(hingePoint.localRotation, targetRotation, openSpeed * Time.deltaTime);
            if (Quaternion.Angle(hingePoint.localRotation, targetRotation) < 0.1f)
                isOpening = false;
        }
    }

    public void UnlockAndOpen()
    {
        if (isUnlocked) return;
        isUnlocked = true;
        isOpening = true;

        // 4. Проигрываем звук открытия ящика
        if (audioSource != null && openSound != null)
        {
            audioSource.PlayOneShot(openSound);
        }
    }
}