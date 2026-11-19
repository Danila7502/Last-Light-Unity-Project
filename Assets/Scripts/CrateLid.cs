using UnityEngine;

public class CrateLid : MonoBehaviour
{
    [Header("Настройки")]
    public bool isUnlocked = false; // Разблокирован ли замок
    public Vector3 openRotation = new Vector3(-120f, 0f, 0f); // Угол открытия
    public float openSpeed = 100f; // Скорость открытия

    [Header("Ссылки")]
    public Transform hingePoint; // Точка вращения (пустой объект)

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

            // Останавливаем анимацию, когда угол достигнут
            if (Quaternion.Angle(hingePoint.localRotation, targetRotation) < 0.1f)
            {
                isOpening = false;
            }
        }
    }

    public void UnlockAndOpen()
    {
        if (isUnlocked) return;
        isUnlocked = true;
        isOpening = true;
    }
}