using UnityEngine;

public class Nail : MonoBehaviour
{
    public BoardedDoor owner;
    public bool isPulled = false;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip popSound;

    public void Pull()
    {
        if (isPulled) return;
        isPulled = true;

        if (audioSource != null && popSound != null)
            audioSource.PlayOneShot(popSound);

        owner?.OnNailPulled(this);
        gameObject.SetActive(false);
    }
}