using UnityEngine;

public class FlyInCircle : MonoBehaviour
{
    [Header("Настройки полета")]
    public float radius = 5f;       // Радиус круга
    public float speed = 1f;        // Скорость полета
    public float heightOffset = 0f; // Если нужно летать не по плоскости, а с подъемом/спуском

    [Header("Ориентация")]
    public bool lookAtDirection = true; // Поворачиваться ли в сторону движения

    private int flyby = -1;
    public void ConfigureFlyby(int index)
    {
        flyby = index;
        angle = index * Mathf.PI + .4f;
        radius = index == 0 ? 4.8f : 5.6f;
        speed = index == 0 ? 1.08f : .89f;
        heightOffset = index == 0 ? -.42f : .5f;
        lookAtDirection = true;
        foreach (var source in GetComponents<AudioSource>()) Destroy(source);
        foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
    }

    private float angle = 0f;
    private Vector3 centerPosition;

    System.Collections.IEnumerator Calls(ManualDrive drive)
    {
        var voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.minDistance = 4;
        voice.maxDistance = 140;
        voice.dopplerLevel = .12f;
        float wait = flyby < 0 ? Random.Range(8f, 60f) : .9f + flyby * 3.2f;
        while (drive)
        {
            float alarm = drive.Alarm;
            voice.volume = Mathf.Lerp(drive.gullVolume, drive.alarmVolume, alarm);
            wait -= Time.deltaTime * (flyby < 0 ? 1 + 6 * alarm : 1 + .3f * alarm);
            if (wait <= 0)
            {
                var clip = alarm > 0 ? Choose(drive.alarmCalls) : null;
                if (!clip) clip = Choose(drive.gullCalls);
                voice.pitch = Random.Range(.87f,1.12f) - .18f * alarm;
                if (clip && !voice.isPlaying) voice.PlayOneShot(clip);
                wait = flyby < 0 ? Random.Range(55f, 93f) : Random.Range(7f, 11f);
            }
            yield return null;
        }
    }

    static AudioClip Choose(AudioClip[] clips)
    {
        AudioClip choice = null;
        int count = 0;
        foreach (var clip in clips)
            if (clip && Random.Range(0, ++count) == 0) choice = clip;
        return choice;
    }

    void Start()
    {
        // Запоминаем текущую позицию как центр круга
        var drive = FindFirstObjectByType<ManualDrive>();
        if (drive) StartCoroutine(Calls(drive));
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
        float y = flyby < 0 ? 0 : heightOffset + .34f * Mathf.Sin(angle * 2);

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