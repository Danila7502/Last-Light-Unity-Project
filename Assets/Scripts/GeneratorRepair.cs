using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(GeneratorWires))]
public class GeneratorRepair : MonoBehaviour
{
    [Header("Деталь и инструмент")]
    [SerializeField] private Item repairPart;        // Сама деталь
    [SerializeField] private Item requiredTool;      // НОВОЕ: Отвёртка
    
    [SerializeField] private GameObject partModel;
    [SerializeField] private Transform motor;
    [SerializeField] private Transform lever;
    [SerializeField] private Renderer televisionScreen;
    [SerializeField] private Light[] poweredLights;
    [SerializeField] private UnityEvent onStarted = new UnityEvent();

    [Header("Звуки ремонта")]
    public AudioSource audioSource;
    public AudioClip denyActionSound;
    public AudioClip insertPartSound;
    public AudioClip pullLeverSound;

    private GeneratorWires wires;
    private GameObject mountedPart;
    private BoxCollider socketTarget;
    private BoxCollider leverTarget;
    private Vector3 hinge;
    private Transform handle;
    private LineRenderer socketOutline;
    private Material outlineMaterial;

    public bool PartInstalled { get; private set; }
    public bool IsRunning { get; private set; }
    public bool HasPower { get; private set; }

    [Header("Мысли генератора")]
    [Tooltip("Задержка перед показом фразы при успешном запуске")]
    public float successThoughtDelay = 1.5f;
    
    [Tooltip("Минимальное время между показами фраз при неудаче (защита от спама)")]
    public float failThoughtCooldown = 6f;
    
    private float lastFailThoughtTime = -999f;
    private readonly string[] failThoughts = { "generator_fail_1", "generator_fail_2", "generator_fail_3" };

    private void Awake()
    {
        SetPower(false);
    }

    // === НОВЫЕ СВОЙСТВА ДЛЯ ПРОВЕРКИ ПРЕДМЕТОВ ===
    public bool HasPart => Inventory.Instance != null && Inventory.Instance.items.Contains(repairPart);
    public bool HasTool => requiredTool != null && Inventory.Instance != null && Inventory.Instance.items.Contains(requiredTool);
    public bool HasPartAndTool => HasPart && HasTool;
    // ================================================

    private void Start()
    {
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;
        
        wires = GetComponent<GeneratorWires>();
        if (motor == null || lever == null || repairPart == null || partModel == null ||
            !wires.TryGetPanelFrame(out Vector3 panelCenter, out Vector3 outward, out Vector3 panelRight))
        {
            Debug.LogError("В Generator Repair не назначена модель, двигатель, рычаг или деталь.", this);
            enabled = false;
            return;
        }

        mountedPart = Instantiate(partModel, motor, false);
        mountedPart.name = "Установленная деталь генератора";
        mountedPart.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        mountedPart.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        MatchPickupScale();
        var partMesh = mountedPart.GetComponentInChildren<Renderer>();
        float modelScale = motor.lossyScale.y;
        Vector3 opening = panelCenter + modelScale *
            (outward * 0.189f - panelRight * 0.192f - Vector3.up * 2.175f);
        Vector2 openingSize = new Vector2(0.826f, 0.541f) * modelScale;
        FitPart(partMesh, opening, outward);
        socketTarget = CreateTarget("Гнездо детали", motor, opening,
            Quaternion.LookRotation(-outward, Vector3.up), new Vector3(openingSize.x, openingSize.y, 0.06f),
            SocketPrompt, InstallPart);
        CreateSocketOutline(opening, openingSize, outward, panelRight);
        mountedPart.SetActive(false);

        MeshFilter gripMesh = FindLeverHandle();
        if (gripMesh == null)
        {
            Debug.LogError("В модели пускового рычага не найдена ручка.", this);
            return;
        }

        handle = gripMesh.transform;
        hinge = handle.position + modelScale *
            (panelRight * 0.334f - outward * 0.119f - Vector3.up * 0.033f);
        Bounds gripBounds = gripMesh.sharedMesh.bounds;
        Vector3 gripSize = Vector3.Scale(gripBounds.size, handle.lossyScale) + Vector3.one * 0.10f;
        leverTarget = CreateTarget("Пусковой рычаг", handle,
            handle.TransformPoint(gripBounds.center) + outward * 0.025f, handle.rotation,
            gripSize, LeverPrompt, PullLever);
    }

    private void MatchPickupScale()
    {
        foreach (Interactable pickup in FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!pickup.isPickup || pickup.item != repairPart || pickup.gameObject.scene != gameObject.scene)
                continue;

            Vector3 size = pickup.transform.lossyScale;
            Vector3 parentScale = motor.lossyScale;
            mountedPart.transform.localScale = new Vector3(size.x / parentScale.x, size.y / parentScale.y, size.z / parentScale.z);
            return;
        }
    }

    private MeshFilter FindLeverHandle()
    {
        MeshFilter grip = null;
        foreach (MeshFilter candidate in lever.GetComponentsInChildren<MeshFilter>())
        {
            if (candidate.sharedMesh != null &&
                (grip == null || candidate.sharedMesh.vertexCount > grip.sharedMesh.vertexCount))
                grip = candidate;
        }
        return grip;
    }

    private void FitPart(Renderer partMesh, Vector3 opening, Vector3 outward)
    {
        Transform mesh = partMesh.transform;
        Bounds bounds = partMesh.localBounds;
        Vector3 extents = bounds.extents;
        float depth = Mathf.Abs(Vector3.Dot(mesh.TransformVector(Vector3.right * extents.x), outward)) +
            Mathf.Abs(Vector3.Dot(mesh.TransformVector(Vector3.up * extents.y), outward)) +
            Mathf.Abs(Vector3.Dot(mesh.TransformVector(Vector3.forward * extents.z), outward));
        Vector3 center = mesh.TransformPoint(bounds.center);
        mountedPart.transform.position += opening - center - outward * (depth + 0.012f);
    }

    private void CreateSocketOutline(Vector3 opening, Vector2 openingSize, Vector3 outward, Vector3 panelRight)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return;

        socketOutline = socketTarget.gameObject.AddComponent<LineRenderer>();
        outlineMaterial = new Material(shader);
        socketOutline.sharedMaterial = outlineMaterial;
        socketOutline.startColor = socketOutline.endColor = new Color(0.84f, 0.68f, 0.39f);
        socketOutline.startWidth = socketOutline.endWidth = 0.005f;
        socketOutline.loop = true;
        socketOutline.positionCount = 4;
        Vector3 center = opening + outward * 0.004f;
        Vector3 horizontal = panelRight * (openingSize.x * 0.5f - 0.005f);
        Vector3 vertical = Vector3.up * (openingSize.y * 0.5f - 0.005f);
        socketOutline.SetPositions(new[] { center - horizontal - vertical, center + horizontal - vertical,
            center + horizontal + vertical, center - horizontal + vertical });
        socketOutline.enabled = false;
    }

    private void LateUpdate()
    {
        if (socketOutline != null)
            socketOutline.enabled = wires.IsComplete && !PartInstalled;
    }

    private void OnDestroy()
    {
        if (outlineMaterial != null)
            Destroy(outlineMaterial);
    }

    private static BoxCollider CreateTarget(string name, Transform parent, Vector3 center, Quaternion rotation,
        Vector3 size, System.Func<string> getPrompt, System.Action interact)
    {
        var target = new GameObject(name);
        target.transform.SetPositionAndRotation(center, rotation);
        target.transform.SetParent(parent, true);
        target.AddComponent<WorldAction>().Configure(getPrompt, interact);
        var collider = target.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        Vector3 scale = target.transform.lossyScale;
        collider.size = new Vector3(size.x / scale.x, size.y / scale.y, size.z / scale.z);
        return collider;
    }

    public bool TryGetAimHit(Ray ray, float range, out RaycastHit hit)
    {
        hit = default;
        if (socketTarget != null && socketTarget.Raycast(ray, out var socket, range))
        {
            hit = socket;
            range = socket.distance;
        }
        if (leverTarget != null && leverTarget.Raycast(ray, out var grip, range))
            hit = grip;
        return hit.collider != null;
    }

    // === ОБНОВЛЁННЫЙ ТЕКСТ ПОДСКАЗКИ ===
    private string SocketPrompt()
    {
        if (PartInstalled) return "Деталь установлена";
        if (!wires.IsComplete) return "Сначала соедините провода в щитке";
        
        // Умная подсказка в зависимости от того, чего не хватает
        if (!HasPart && !HasTool) return "Нужны деталь и отвёртка";
        if (!HasPart) return "Нужна деталь генератора";
        if (!HasTool) return "Нужна отвёртка";
        
        return "Нажмите E — установить деталь";
    }

    /// <summary>
    /// Склонение слова "провод" в зависимости от количества
    /// </summary>
    private string GetWiresWord(int count)
    {
        int lastTwo = count % 100;
        int lastOne = count % 10;
        
        // 11-19 всегда "проводов"
        if (lastTwo >= 11 && lastTwo <= 19) return "проводов";
        
        // 1 провод, 21 провод, 31 провод...
        if (lastOne == 1) return "провод";
        
        // 2-4 провода, 22-24 провода...
        if (lastOne >= 2 && lastOne <= 4) return "провода";
        
        // 0, 5-20, 25-30... проводов
        return "проводов";
    }
    // =====================================

    private string LeverPrompt()
    {
        if (IsRunning) return "Генератор работает";
        if (!wires.IsComplete) return "Сначала соедините провода в щитке";
        if (!PartInstalled) return "Сначала установите деталь";
        return "Нажмите E — потянуть пусковой рычаг";
    }

    // === ОБНОВЛЁННАЯ ЛОГИКА УСТАНОВКИ ===
    private void InstallPart()
    {
        if (PartInstalled || !wires.IsComplete)
        {
            PlaySound(denyActionSound);
            return;
        }

        // Проверяем наличие обоих предметов
        if (!HasPartAndTool)
        {
            PlaySound(denyActionSound);
            return;
        }

        PlaySound(insertPartSound);

        // Удаляем ОБА предмета из инвентаря
        Inventory.Instance.items.Remove(repairPart);
        Inventory.Instance.items.Remove(requiredTool);
        
        PartInstalled = true;
        mountedPart.SetActive(true);
    }
    // =====================================

    private void PullLever()
    {
        // === НЕУДАЧА: чего-то не хватает ===
        if (!wires.IsComplete || !PartInstalled)
        {
            PlaySound(denyActionSound);
            
            // Показываем случайную фразу, если прошел кулдаун
            if (Time.time - lastFailThoughtTime >= failThoughtCooldown)
            {
                string randomId = failThoughts[Random.Range(0, failThoughts.Length)];
                ThoughtsManager.TriggerThought(randomId);
                lastFailThoughtTime = Time.time;
            }
            return;
        }

        // === НЕЛЬЗЯ ДЕРНУТЬ ПОВТОРНО ===
        if (IsRunning)
        {
            PlaySound(denyActionSound);
            return;
        }

        // === УСПЕХ: запускаем генератор ===
        PlaySound(pullLeverSound);
        IsRunning = true;
        StartCoroutine(StartGenerator());
    }

    private IEnumerator StartGenerator()
    {
        const float pullAngle = -55f;
        float angle = 0f;
        for (float time = 0f; time < 0.35f; time += Time.deltaTime)
        {
            float next = Mathf.SmoothStep(0f, pullAngle, time / 0.35f);
            handle.RotateAround(hinge, Vector3.up, next - angle);
            angle = next;
            yield return null;
        }
        handle.RotateAround(hinge, Vector3.up, pullAngle - angle);
        SetPower(true);
        // === НОВОЕ: Фраза успеха с задержкой ===
        Invoke(nameof(TriggerSuccessThought), successThoughtDelay);
        GeneratorPowerEffects effects = GetComponent<GeneratorPowerEffects>();
        if (effects == null)
        {
            effects = gameObject.AddComponent<GeneratorPowerEffects>();
        }
        effects.Activate(motor, televisionScreen);
        onStarted.Invoke();
    }

    private void SetPower(bool enabled)
    {
        HasPower = enabled;
        
        Debug.Log($"[ГЕНЕРАТОР] SetPower вызван: {enabled}");

        // Находим все лампы в сцене и включаем/выключаем их
        LampController[] allLamps = FindObjectsByType<LampController>(FindObjectsSortMode.None);
        
        Debug.Log($"[ГЕНЕРАТОР] Найдено LampController в сцене: {allLamps.Length}");
        
        foreach (LampController lamp in allLamps)
        {
            if (lamp != null)
            {
                Debug.Log($"[ГЕНЕРАТОР] Вызываем SetPower на: {lamp.gameObject.name}");
                lamp.SetPower(enabled);
            }
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
    private void TriggerSuccessThought()
    {
        ThoughtsManager.TriggerThought("generator_success");
    }
}