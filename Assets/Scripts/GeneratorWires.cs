using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class GeneratorWires : MonoBehaviour
{
    [Header("Предметы")]
    [SerializeField] private Item requiredWires;  
    [SerializeField] private int requiredWiresCount = 3;  // НОВОЕ: сколько проводов нужно
    [SerializeField] private Item requiredTape;
    [SerializeField] private Image crosshair;
    [SerializeField] private BoxCollider housingCollider;
    [SerializeField] private UnityEvent onWiresConnected = new UnityEvent();

    [Header("Модели генератора")]
    public GameObject brokenModel; // Перетащи сюда Generator_Broken
    public GameObject fixedModel;  // Перетащи сюда Generator_Fixed

    [Header("Звуки щитка")]
    public AudioSource audioSource;
    public AudioClip denyOpenSound;    // 1. Нет проводов в инвентаре (ошибка)
    public AudioClip openPanelSound;   // 2. Успешное открытие мини-игры
    public AudioClip connectWireSound; // 3. Соединение провода (играет при каждом успехе)
    public AudioClip closePanelSound;  // 4. Нажатие кнопки "Готово" / закрытие

    private static readonly Dictionary<Collider, GeneratorWires> PanelsByHousing = new();
    // Lower row positions for pink, red, violet, green, yellow and cyan.
    private static readonly int[] LowerPositions = { 2, 4, 3, 5, 0, 1 };
    private static readonly Color[] WireColors =
    {
        new Color32(177, 102, 139, 255),
        new Color32(171, 63, 61, 255),
        new Color32(110, 91, 161, 255),
        new Color32(86, 145, 90, 255),
        new Color32(171, 149, 70, 255),
        new Color32(87, 149, 157, 255)
    };
    private const int WireSides = 14;
    private const int WireSections = 32;
    private static readonly int[] WireTriangles = MakeWireTriangles();

    private readonly Vector3[] upper = new Vector3[WireColors.Length];
    private readonly Vector3[] lower = new Vector3[WireColors.Length];
    private readonly MeshRenderer[] wires = new MeshRenderer[WireColors.Length];
    private readonly Mesh[] wireMeshes = new Mesh[WireColors.Length];
    private readonly Material[] wireMaterials = new Material[WireColors.Length];
    private readonly Vector3[] wireVertices = new Vector3[(WireSections + 1) * WireSides];
    private readonly bool[] connected = new bool[WireColors.Length];
    private Vector3 center;
    private Vector3 up;
    private Vector3 outward;
    private Quaternion panelView;
    private float panelWidth;
    private float panelHeight;
    private float wireRadius;
    private Shader rubberShader;
    private BoxCollider interactionCollider;
    private Camera repairCamera;
    private Vector3 savedPosition;
    private Quaternion savedRotation;
    private PlayerMovement pausedMovement;
    private bool crosshairWasVisible;
    private int dragged = -1;
    private int connectedCount;
    private string feedback;

    public bool IsOpen => repairCamera != null;
    public static int ClosedFrame { get; private set; } = -1;
    public bool IsComplete => connectedCount == WireColors.Length;
    public int RequiredWiresCount => requiredWiresCount;
    public Item RequiredWiresItem => requiredWires;

    public bool HasWires => requiredWires != null && Inventory.Instance != null && 
        Inventory.Instance.GetItemCount(requiredWires) >= requiredWiresCount;
    public bool HasTape => requiredTape != null && Inventory.Instance != null && 
        Inventory.Instance.items.Contains(requiredTape);
    public bool HasAllRequiredItems => HasWires && HasTape;

    /// <summary>
    /// Сколько проводов не хватает (0 если достаточно)
    /// </summary>
    public int MissingWiresCount
    {
        get
        {
            if (requiredWires == null || Inventory.Instance == null) return requiredWiresCount;
            int have = Inventory.Instance.GetItemCount(requiredWires);
            return Mathf.Max(0, requiredWiresCount - have);
        }
    }

    public bool TryGetPanelFrame(out Vector3 panelCenter, out Vector3 forward, out Vector3 right)
    {
        panelCenter = center;
        forward = outward;
        right = panelView * Vector3.right;
        return interactionCollider != null;
    }

    private void Awake()
    {
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f; // Звуки интерфейса/щитка лучше делать 2D

        if (!ReadTerminals())
        {
            enabled = false;
            return;
        }

        Vector3 right = (upper[upper.Length - 1] - upper[0]).normalized;
        up = Vector3.ProjectOnPlane(upper[0] - lower[4], right).normalized;
        outward = Vector3.Cross(up, right).normalized;
        panelView = Quaternion.LookRotation(-outward, up);
        panelWidth = Vector3.Distance(upper[0], upper[upper.Length - 1]);
        panelHeight = Vector3.Dot(upper[0] - lower[4], up);
        center = (upper[0] + upper[upper.Length - 1] + lower[4] + lower[3]) * 0.25f;
        wireRadius = panelHeight * 0.0095f;

        // Place the wire ends at the inward tips of the two rows of terminals.
        for (int i = 0; i < wires.Length; i++)
        {
            upper[i] += panelHeight * (-up * 0.045f + outward * 0.009f);
            lower[i] += panelHeight * (up * 0.045f + outward * 0.009f);
        }

        rubberShader = Shader.Find("Universal Render Pipeline/Lit");
        if (rubberShader == null)
        {
            Debug.LogError("Не найден шейдер проводов генератора.", this);
            enabled = false;
            return;
        }

        var target = new GameObject("Зона взаимодействия щитка");
        target.transform.SetParent(transform, false);
        target.transform.SetPositionAndRotation(center + outward * panelHeight * 0.05f, panelView);
        Vector3 scale = target.transform.lossyScale;
        interactionCollider = target.AddComponent<BoxCollider>();
        interactionCollider.isTrigger = true;
        interactionCollider.size = new Vector3(panelWidth * 1.2f / scale.x,
            panelHeight * 1.15f / scale.y, panelHeight * 0.08f / scale.z);

        if (housingCollider == null)
        {
            // The original main scene keeps the motor and its panel as separate model instances.
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "generator_motor")
                {
                    housingCollider = root.GetComponentInChildren<BoxCollider>();
                    break;
                }
            }
        }
    }

    internal static void ResolveInteraction(Ray ray, float range, ref RaycastHit hit)
    {
        if (!PanelsByHousing.TryGetValue(hit.collider, out GeneratorWires panel) ||
            Vector3.Dot(ray.direction, panel.outward) >= 0f)
            return;

        // Ignore this housing only if the ray actually reaches its recessed panel.
        bool found = panel.interactionCollider.Raycast(ray, out RaycastHit face, range);
        if (panel.TryGetComponent(out GeneratorRepair repair) &&
            repair.TryGetAimHit(ray, found ? face.distance : range, out var control))
        {
            found = true;
            face = control;
        }
        if (!found)
            return;

        foreach (RaycastHit obstruction in Physics.RaycastAll(ray, face.distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            if (obstruction.collider != panel.housingCollider &&
                obstruction.collider != face.collider &&
                PlayerInteraction.CanBlockInteractionRay(obstruction.collider))
                return;
        }

        hit = face;
    }

    private void OnEnable()
    {
        if (housingCollider != null && interactionCollider != null)
            PanelsByHousing[housingCollider] = this;
        if (interactionCollider != null)
            interactionCollider.enabled = true;
    }


    private bool ReadTerminals()
    {
        var meshes = new List<Renderer>();
        foreach (MeshFilter mesh in GetComponentsInChildren<MeshFilter>(true))
        {
            if (mesh.sharedMesh != null && mesh.TryGetComponent(out Renderer renderer))
                meshes.Add(renderer);
        }

        int count = wires.Length;
        if (meshes.Count != count * 2 + 1)
        {
            Debug.LogError($"Щиток генератора: ожидалось 12 клемм и корпус, найдено мешей: {meshes.Count}.", this);
            return false;
        }

        // The housing is much larger than every terminal.
        meshes.Sort((a, b) => a.bounds.size.sqrMagnitude.CompareTo(b.bounds.size.sqrMagnitude));
        var terminals = new Vector3[count * 2];
        for (int i = 0; i < terminals.Length; i++)
            terminals[i] = meshes[i].bounds.center;
        Array.Sort(terminals, (a, b) => a.y.CompareTo(b.y));

        Vector3 axis = (terminals[count + 1] - terminals[count]).normalized;
        var horizontalOrder = Comparer<Vector3>.Create(
            (a, b) => Vector3.Dot(a - b, axis).CompareTo(0f));
        Array.Sort(terminals, count, count, horizontalOrder);

        // On the upper row the widest gap is between green and yellow.
        // Its position identifies which end of the row is on the left.
        int widestGap = 0;
        for (int i = 1; i < count - 1; i++)
        {
            if ((terminals[count + i + 1] - terminals[count + i]).sqrMagnitude >
                (terminals[count + widestGap + 1] - terminals[count + widestGap]).sqrMagnitude)
                widestGap = i;
        }

        bool reverse = widestGap < (count - 1) / 2;
        Array.Sort(terminals, 0, count, horizontalOrder);
        if (reverse)
        {
            Array.Reverse(terminals, 0, count);
            Array.Reverse(terminals, count, count);
        }

        for (int i = 0; i < count; i++)
        {
            upper[i] = terminals[count + i];
            lower[i] = terminals[LowerPositions[i]];
        }
        return true;
    }

    public bool TryOpen(PlayerMovement movement, Camera camera)
    {
        if (!isActiveAndEnabled || camera == null || IsComplete)
            return false;

        if (!HasAllRequiredItems)
        {
            PlaySound(denyOpenSound);
            
            // Показываем временную подсказку
            int missingWires = MissingWiresCount;
            if (missingWires > 0)
                feedback = $"Нужно найти ещё {missingWires} {GetWiresWord(missingWires)}";
            else if (!HasTape)
                feedback = "Нужна изолента";
            
            return false;
        }

        if (IsOpen)
            return true;

        PlaySound(openPanelSound);

        repairCamera = camera;
        savedPosition = camera.transform.position;
        savedRotation = camera.transform.rotation;
        if (movement != null && movement.enabled)
        {
            pausedMovement = movement;
            movement.enabled = false;
        }

        if (crosshair != null)
        {
            crosshairWasVisible = crosshair.enabled;
            crosshair.enabled = false;
        }

        FramePanel();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        feedback = null;
        return true;
    }

    private void FramePanel()
    {
        float halfFov = repairCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float frame = Mathf.Max(panelHeight, panelWidth / repairCamera.aspect);
        float distance = Mathf.Max(frame * 0.8f / Mathf.Tan(halfFov),
            repairCamera.nearClipPlane + panelHeight * 0.2f);
        repairCamera.transform.SetPositionAndRotation(
            center - up * (panelHeight * .055f) + outward * (distance * 1.075f), panelView);
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1) ||
            (IsComplete && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))))
        {
            Close();
            return;
        }

        FramePanel();
        Vector2 mouse = Input.mousePosition;
        if (dragged < 0 && Input.GetMouseButtonDown(0))
        {
            int terminal = FindTerminal(upper, mouse);
            if (terminal >= 0 && !connected[terminal])
            {
                dragged = terminal;
                feedback = null;
                SetWire(dragged, upper[dragged]);
            }
        }

        if (dragged < 0)
            return;

        if (Input.GetMouseButtonUp(0))
        {
            int wire = dragged;
            dragged = -1;
            if (FindTerminal(lower, mouse) == wire)
            {
                ConnectWire(wire);
            }
            else
            {
                wires[wire].enabled = false;
                feedback = "Выбери нижнюю клемму того же цвета";
            }
            return;
        }

        Plane panel = new Plane(outward, upper[dragged]);
        Ray pointer = repairCamera.ScreenPointToRay(mouse);
        if (panel.Raycast(pointer, out float distance))
        {
            Vector3 point = pointer.GetPoint(distance);
            Vector3 offset = point - center;
            Vector3 right = panelView * Vector3.right;
            float x = Mathf.Clamp(Vector3.Dot(offset, right), -panelWidth * 0.55f, panelWidth * 0.55f);
            float y = Mathf.Clamp(Vector3.Dot(offset, up), -panelHeight * 0.46f, panelHeight * 0.46f);
            SetWire(dragged, center + right * x + up * y +
                outward * Vector3.Dot(upper[dragged] - center, outward));
        }
    }

    private void ConnectWire(int wire)
    {
        SetWire(wire, lower[wire]);
        connected[wire] = true;
        connectedCount++;

        PlaySound(connectWireSound);

        if (!IsComplete)
            return;

        // === НОВОЕ: СКРЫВАЕМ ТОЛЬКО ВИЗУАЛЬНЫЕ КОМПОНЕНТЫ ===
        if (brokenModel != null)
        {
            // Отключаем все рендереры на сломанной модели
            Renderer[] renderers = brokenModel.GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                renderer.enabled = false;
            }
        }

        if (fixedModel != null)
        {
            fixedModel.SetActive(true);
        }
        // ========================================
        // ========================================

        if (Inventory.Instance != null)
        {
            Inventory.Instance.RemoveItems(requiredWires, requiredWiresCount);
            Inventory.Instance.RemoveItems(requiredTape, 1);
        }
            
        onWiresConnected.Invoke();
    }

    private int FindTerminal(Vector3[] terminals, Vector2 mouse)
    {
        float radius = Mathf.Clamp(repairCamera.pixelHeight * 0.030f, 8f, 38f);
        float nearestDistance = radius * radius;
        int nearest = -1;
        for (int i = 0; i < terminals.Length; i++)
        {
            Vector3 center = terminals[i] + up * (terminals == upper ? 1f : -1f) * panelHeight * 0.045f;
            Vector2 tip = repairCamera.WorldToScreenPoint(terminals[i]);
            Vector2 shaft = (Vector2)repairCamera.WorldToScreenPoint(center) - tip;
            float along = Mathf.Clamp01(Vector2.Dot(mouse - tip, shaft) / Mathf.Max(shaft.sqrMagnitude, 0.001f));
            float distance = (tip + shaft * along - mouse).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = i;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    private void SetWire(int index, Vector3 end)
    {
        if (wires[index] == null)
        {
            var wire = new GameObject($"Провод {index + 1}");
            wire.transform.SetParent(transform, false);
            var mesh = new Mesh { name = wire.name };
            mesh.MarkDynamic();
            mesh.vertices = wireVertices;
            mesh.triangles = WireTriangles;
            wire.AddComponent<MeshFilter>().sharedMesh = mesh;
            wireMeshes[index] = mesh;

            Material rubber = new Material(rubberShader);
            rubber.SetColor("_BaseColor", WireColors[index]);
            rubber.SetFloat("_Smoothness", 0.34f);
            rubber.SetColor("_EmissionColor", WireColors[index] * 0.08f);
            rubber.EnableKeyword("_EMISSION");
            wireMaterials[index] = rubber;
            wires[index] = wire.AddComponent<MeshRenderer>();
            wires[index].sharedMaterial = rubber;
        }

        Vector3 start = upper[index];
        float length = Vector3.Distance(start, end);
        wires[index].enabled = length > 0.002f;
        if (!wires[index].enabled)
            return;

        // Leave the terminals vertically, with slack and clearance where cables cross.
        float span = Mathf.Min(length, panelHeight);
        float drop = Mathf.Max(0f, Vector3.Dot(start - end, up));
        Vector3 bend = outward * (span * (.055f + index * .035f));
        Vector3 slack = (panelView * Vector3.right) * (span * (index % 2 == 0 ? .045f : -.045f));
        Vector3 first = Vector3.Lerp(start, end, .08f) - up * (drop * .38f) + bend + slack;
        Vector3 second = Vector3.Lerp(start, end, .92f) + up * (drop * .29f) + bend + slack * .55f;
        Transform wireTransform = wires[index].transform;
        for (int section = 0; section <= WireSections; section++)
        {
            float t = (float)section / WireSections;
            Vector3 a = Vector3.Lerp(start, first, t);
            Vector3 b = Vector3.Lerp(first, second, t);
            Vector3 c = Vector3.Lerp(second, end, t);
            Vector3 left = Vector3.Lerp(a, b, t);
            Vector3 right = Vector3.Lerp(b, c, t);
            Vector3 axis = (right - left).normalized;
            Vector3 side = Vector3.Cross(axis, outward).normalized;
            Vector3 normal = Vector3.Cross(side, axis);
            Vector3 middle = Vector3.Lerp(left, right, t);
            for (int point = 0; point < WireSides; point++)
            {
                float angle = point * (2f * Mathf.PI / WireSides);
                Vector3 surface = middle + wireRadius * (side * Mathf.Cos(angle) + normal * Mathf.Sin(angle));
                wireVertices[section * WireSides + point] = wireTransform.InverseTransformPoint(surface);
            }
        }
        Mesh wireMesh = wireMeshes[index];
        wireMesh.vertices = wireVertices;
        wireMesh.RecalculateNormals();
        wireMesh.RecalculateBounds();
    }

    private static int[] MakeWireTriangles()
    {
        var indices = new int[WireSections * WireSides * 6];
        int index = 0;
        for (int section = 0; section < WireSections; section++)
        for (int side = 0; side < WireSides; side++)
        {
            int current = section * WireSides + side;
            int next = section * WireSides + (side + 1) % WireSides;
            indices[index++] = current;
            indices[index++] = current + WireSides;
            indices[index++] = next;
            indices[index++] = next;
            indices[index++] = current + WireSides;
            indices[index++] = next + WireSides;
        }
        return indices;
    }

    private void OnGUI()
    {
        if (!IsOpen)
            return;

        float width = Mathf.Min(460f, Screen.width - 20f);
        var area = new Rect((Screen.width - width) / 2f, Screen.height - 76f, width, 66f);
        GUILayout.BeginArea(area, GUI.skin.box);
        GUILayout.Label(IsComplete
            ? "Провода подключены"
            : feedback ?? $"Перетащи провод сверху вниз к клемме того же цвета  •  {connectedCount} из {wires.Length}");
        bool close = GUILayout.Button(IsComplete ? "Готово" : "Закрыть");
        GUILayout.EndArea();
        if (close)
            Close();
    }

    private void OnDisable()
    {
        if (housingCollider != null)
            PanelsByHousing.Remove(housingCollider);
        if (interactionCollider != null)
            interactionCollider.enabled = false;
        Close();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < wires.Length; i++)
        {
            Destroy(wireMeshes[i]);
            Destroy(wireMaterials[i]);
        }
    }

    private void Close()
    {
        if (!IsOpen)
            return;

        ClosedFrame = Time.frameCount;
        PlaySound(closePanelSound);

        if (dragged >= 0)
            wires[dragged].enabled = false;
        dragged = -1;
        repairCamera.transform.SetPositionAndRotation(savedPosition, savedRotation);
        repairCamera = null;

        if (pausedMovement != null)
            pausedMovement.enabled = true;
        pausedMovement = null;

        if (crosshair != null)
            crosshair.enabled = crosshairWasVisible;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    /// <summary>
    /// Возвращает подсказку для взаимодействия со щитком
    /// </summary>
    public string GetPrompt()
    {
        if (IsComplete) return "Провода подключены";
        
        int missingWires = MissingWiresCount;
        if (missingWires > 0)
            return $"Нужно найти ещё {missingWires} {GetWiresWord(missingWires)}";
        
        if (!HasTape)
            return "Нужна изолента";
        
        return "Нажмите E — чинить щиток";
    }

    private string GetWiresWord(int count)
    {
        int lastTwo = count % 100;
        int lastOne = count % 10;
        if (lastTwo >= 11 && lastTwo <= 19) return "проводов";
        if (lastOne == 1) return "провод";
        if (lastOne >= 2 && lastOne <= 4) return "провода";
        return "проводов";
    }
}
