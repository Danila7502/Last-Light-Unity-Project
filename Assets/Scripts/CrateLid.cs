using UnityEngine;

public class CrateLid : MonoBehaviour
{
    [Header("Настройки")]
    public bool isUnlocked = false;
    public Vector3 openRotation = new Vector3(-120f, 0f, 0f);
    public float openSpeed = 100f;

    [Header("Ссылки")]
    public Transform hingePoint; // Сюда перетащить LidHinge

    private Quaternion targetRotation;
    private bool isOpening = false;

    void Start()
    {
        if (hingePoint == null) hingePoint = transform;
        targetRotation = Quaternion.Euler(openRotation);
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
    }
}