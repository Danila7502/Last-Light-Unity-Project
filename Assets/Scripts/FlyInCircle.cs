using UnityEngine;

public class FlyInCircle : MonoBehaviour
{
    [Header("Настройки полета")]
    public float radius = 5f;       // Радиус круга
    public float speed = 1f;        // Скорость полета
    public float heightOffset = 0f; // Если нужно летать не по плоскости, а с подъемом/спуском

    [Header("Ориентация")]
    public bool lookAtDirection = true; // Поворачиваться ли в сторону движения

    private float angle = 0f;
    private Vector3 centerPosition;

    void Start()
    {
        // Запоминаем текущую позицию как центр круга
        centerPosition = transform.position;
    }

    void Update()
    {
        // Увеличиваем угол со временем
        angle += speed * Time.deltaTime;

        // Вычисляем новую позицию по формуле круга
        float x = Mathf.Cos(angle) * radius;
        float z = Mathf.Sin(angle) * radius;

        // Если хочешь, чтобы она еще и вверх-вниз летала, раскомментируй строку ниже:
        // float y = Mathf.Sin(angle * 2) * heightOffset; 
        float y = 0;

        // Применяем позицию относительно центра
        transform.position = new Vector3(centerPosition.x + x, centerPosition.y + y, centerPosition.z + z);

        // Если нужно, чтобы птица смотрела вперед по ходу движения
        if (lookAtDirection)
        {
            // Вычисляем точку чуть ahead (впереди) по кругу, чтобы повернуться к ней
            float nextAngle = angle + 0.1f;
            float nextX = Mathf.Cos(nextAngle) * radius;
            float nextZ = Mathf.Sin(nextAngle) * radius;

            Vector3 lookTarget = new Vector3(centerPosition.x + nextX, transform.position.y, centerPosition.z + nextZ);
            transform.LookAt(lookTarget);
        }
    }
}