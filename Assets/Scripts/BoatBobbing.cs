using UnityEngine;

public class BoatBobbing : MonoBehaviour
{
    [Header("Настройки покачивания")]
    public float bobSpeed = 1f;           // Скорость покачивания
    public float bobHeight = 0.2f;        // Амплитуда движения вверх-вниз
    public float rollAmount = 2f;         // Амплитуда крена (влево-вправо)
    public float pitchAmount = 1f;        // Амплитуда тангажа (вперед-назад)

    private Vector3 startPosition;
    private Quaternion startRotation;
    private float timeOffset;

    void Start()
    {
        // Запоминаем начальную позицию и поворот
        startPosition = transform.position;
        startRotation = transform.rotation;

        // Добавляем случайное смещение по времени, чтобы лодки качались не синхронно
        timeOffset = Random.Range(0f, Mathf.PI * 2);
    }

    void Update()
    {
        // Вычисляем время с учетом смещения
        float time = Time.time * bobSpeed + timeOffset;

        // Движение вверх-вниз (синусоида)
        float yOffset = Mathf.Sin(time) * bobHeight;

        // Крен (вращение вокруг оси Z) - тоже синусоида, но с другой частотой
        float roll = Mathf.Sin(time * 0.8f) * rollAmount;

        // Тангаж (вращение вокруг оси X) - еще одна синусоида
        float pitch = Mathf.Sin(time * 0.6f) * pitchAmount;

        // Применяем позицию
        transform.position = startPosition + new Vector3(0, yOffset, 0);

        // Применяем вращение относительно начального поворота
        transform.rotation = startRotation * Quaternion.Euler(pitch, 0, roll);
    }
}