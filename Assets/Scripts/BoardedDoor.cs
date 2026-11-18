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
    public AudioClip boardFallSound;

    private int pulledCount = 0;
    private bool doorOpened = false;

    void Start()
    {
        if (door != null) door.isLocked = true;
    }

    public bool CanPullNail(Nail nail)
    {
        if (doorOpened) return false;
        if (nail == null || nail.isPulled) return false;
        if (Inventory.Instance == null || !Inventory.Instance.HasItem(requiredTool))
        {
            Debug.Log("Заколочено. Нужен лом.");
            return false;
        }
        return true;
    }

    public void OnNailPulled(Nail nail)
    {
        pulledCount++;
        Debug.Log($"Гвоздь выдернут: {pulledCount}/{nails.Length}");

        if (pulledCount % 2 == 0 && boards != null)
        {
            int boardIndex = (pulledCount / 2) - 1;
            if (boardIndex >= 0 && boardIndex < boards.Length && boards[boardIndex] != null)
                DropBoard(boards[boardIndex]);
        }

        if (pulledCount >= nails.Length && !doorOpened)
        {
            doorOpened = true;
            if (door != null) door.isLocked = false;
            Debug.Log("Туалет открыт.");
        }
    }

    void DropBoard(GameObject board)
    {
        Rigidbody rb = board.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.AddForce(Vector3.down * 2f, ForceMode.Impulse);
        }
        else
        {
            board.SetActive(false);
        }

        if (audioSource != null && boardFallSound != null)
            audioSource.PlayOneShot(boardFallSound);
    }
}