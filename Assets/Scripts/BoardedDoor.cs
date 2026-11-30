using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class BoardedDoor : MonoBehaviour
{
    [Header("Boards & Nails")]
    public GameObject[] boards = Array.Empty<GameObject>();
    public Nail[] nails = Array.Empty<Nail>();

    [Header("Door")]
    public DoorController door;

    [Header("Tool")]
    public string requiredTool = "Лом";

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip boardFallSound; // Звук удара доски об пол

    private bool doorOpened = false;

    void Start()
    {
        if (door != null && Array.Exists(nails, nail => nail != null))
            door.isLocked = true;
        
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.spatialBlend = 1f;
    }

    public bool HasRequiredTool => Inventory.Instance != null && Inventory.Instance.HasItem(requiredTool);

    public bool CanPullNail(Nail nail, CrowbarManager crowbar)
    {
        return !doorOpened && nail != null && nail.owner == this && !nail.isPulled &&
            HasRequiredTool && crowbar != null && crowbar.IsEquipped;
    }

    public bool TryGetNailHit(Ray ray, float distance, out RaycastHit hit)
    {
        hit = default;
        bool found = false;
        foreach (Nail nail in nails)
        {
            if (nail != null && nail.isActiveAndEnabled && !nail.isPulled &&
                nail.TryGetComponent(out Collider target) && target.Raycast(ray, out RaycastHit candidate, distance))
            {
                distance = candidate.distance;
                hit = candidate;
                found = true;
            }
        }
        return found;
    }

    public void OnNailPulled(Nail nail)
    {
        if (doorOpened || Array.IndexOf(nails, nail) < 0)
            return;

        foreach (GameObject board in boards)
        {
            if (board == null || !nail.transform.IsChildOf(board.transform))
                continue;

            if (!Array.Exists(nails, other => other != null && !other.isPulled &&
                other.transform.IsChildOf(board.transform)))
            {
                DropBoard(board);
            }
            break;
        }

        if (Array.Exists(nails, other => other != null && !other.isPulled))
            return;

        doorOpened = true;
        if (door != null)
            door.isLocked = false;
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
