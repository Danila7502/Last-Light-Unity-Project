using UnityEngine;

public class RainFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform player;

    [Header("Offset")]
    public Vector3 offset = new Vector3(0, 20, 0);

    [Header("Smoothing")]
    public bool smoothFollow = true;
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        if (player == null) return;

        Vector3 targetPosition = player.position + offset;

        if (smoothFollow)
        {
            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                smoothSpeed * Time.deltaTime
            );
        }
        else
        {
            transform.position = targetPosition;
        }

        transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
    }
}