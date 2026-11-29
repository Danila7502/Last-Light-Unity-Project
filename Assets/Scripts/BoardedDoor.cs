using UnityEngine;

public class BoardedDoor : MonoBehaviour
{
    [Header("Boards & Nails")]
    public GameObject[] boards;   // 2 доски
    public Nail[] nails;          // 4 гвоздя

    [Header("Door")]
    public DoorController door;

    [Header("Tool")]
    public string requiredTool = "Лом";

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip boardFallSound; // Звук удара доски об пол

    private int pulledCount = 0;
    private bool doorOpened = false;

    void Start()
    {
        if (door != null) door.isLocked = true;
        
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.spatialBlend = 1f;
    }

    public bool CanPullNail(Nail nail)
    {
        if (doorOpened) return false;
        if (nail == null || nail.isPulled) return false;
        
        // Проверяем, что лом в руке (а не просто в инвентаре)
           CrowbarManager crowbar = FindFirstObjectByType<CrowbarManager>();
        if (crowbar == null || !crowbar.IsEquipped)
        {
            Debug.Log("Нужно взять лом в руку (нажмите J).");
            return false;
        }
        
        return true;
    }

    public void OnNailPulled(Nail nail)
    {
        pulledCount++;
        Debug.Log($"Гвоздей выдернуто: {pulledCount}/{nails.Length}");

        // Каждые 2 гвоздя снимаем одну доску
        if (pulledCount % 2 == 0 && boards != null)
        {
            int boardIndex = (pulledCount / 2) - 1;
            if (boardIndex >= 0 && boardIndex < boards.Length && boards[boardIndex] != null)
            {
                DropBoard(boards[boardIndex]);
            }
        }

        if (pulledCount >= nails.Length && !doorOpened)
        {
            doorOpened = true;
            if (door != null) 
            {
                door.isLocked = false;
                Debug.Log("Дверь разблокирована.");
            }
        }
    }

    void DropBoard(GameObject board)
    {
        Rigidbody rb = board.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            // Добавляем случайный крутящий момент для реалистичного падения
            rb.AddForce(Vector3.down * 3f + transform.forward * 1f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.Impulse);
        }
        else
        {
            board.SetActive(false);
        }

        // Играем звук падения
        if (audioSource != null && boardFallSound != null)
        {
            audioSource.PlayOneShot(boardFallSound);
        }
    }
}