using UnityEngine;

public sealed class FallingLock : MonoBehaviour
{
    Rigidbody body;
    AudioClip landing;
    bool landed;

    public void Begin(Rigidbody target, AudioClip sound)
    {
        body = target;
        landing = sound;
        body.useGravity = false;
    }

    void FixedUpdate()
    {
        if (!landed) body.AddForce(Physics.gravity * .46f, ForceMode.Acceleration);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (landed) return;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < .55f) continue;
            landed = true;
            body.useGravity = true;
            if (landing)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.spatialBlend = 1;
                source.minDistance = 1.8f;
                source.dopplerLevel = 0;
                source.PlayOneShot(landing, .8f);
            }
            Destroy(this);
            break;
        }
    }
}
