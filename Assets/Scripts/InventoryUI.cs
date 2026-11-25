using UnityEngine;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public TextMeshProUGUI inventoryText;

    private static readonly Color PanelColor = new Color32(23, 31, 32, 248);
    private static readonly Color SlotColor = new Color32(48, 58, 57, 255);
    private static readonly Color AccentColor = new Color32(180, 157, 108, 255);
    private static readonly Color BeltFill = new Color32(18, 26, 27, 125);
    private static readonly Color BeltEdge = new Color32(194, 181, 145, 120);
    private static readonly Color EmptySlot = new Color32(22, 30, 31, 78);
    private static InventoryUI instance;
    private PlayerMovement movement;
    private PlayerMovement pausedMovement;
    private Item reading;
    private bool showingBag;
    private Vector2 scroll;
    private GUIStyle title;
    private GUIStyle hint;
    private GUIStyle body;
    private GUIStyle caption;

    public static bool IsModal => instance != null && (instance.showingBag || instance.reading != null);
    private bool IsRepairing => movement != null && !movement.enabled && !IsModal;

    private void Awake()
    {
        instance = this;
        if (inventoryText != null)
            inventoryText.enabled = false;
    }

    private void Start() => movement = FindFirstObjectByType<PlayerMovement>();

    public static void Read(Item note)
    {
        if (instance == null || note == null || string.IsNullOrWhiteSpace(note.noteText))
            return;

        instance.PausePlayer();
        instance.reading = note;
    }

    private void Update()
    {
        if (IsRepairing)
            return;

        if (Input.GetKeyDown(KeyCode.Escape) && IsModal)
            GoBack();
        else if (Input.GetKeyDown(KeyCode.Tab) && reading == null)
        {
            if (showingBag)
                GoBack();
            else
            {
                PausePlayer();
                showingBag = true;
            }
        }
    }

    private void PausePlayer()
    {
        if (IsModal)
            return;
        if (movement != null && movement.enabled)
        {
            pausedMovement = movement;
            movement.enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void GoBack()
    {
        if (reading != null)
            reading = null;
        else
            showingBag = false;
        if (!IsModal)
            ReleasePlayer();
    }

    private void ReleasePlayer()
    {
        if (pausedMovement == null)
            return;

        pausedMovement.enabled = true;
        pausedMovement = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        if (instance != this)
            return;
        reading = null;
        showingBag = false;
        ReleasePlayer();
        instance = null;
    }

    private void OnGUI()
    {
        if (Inventory.Instance == null || IsRepairing)
            return;

        if (title == null)
        {
            title = MakeStyle(21, FontStyle.Bold, new Color32(237, 227, 202, 255));
            hint = MakeStyle(14, FontStyle.Normal, new Color32(187, 188, 169, 255));
            body = MakeStyle(17, FontStyle.Normal, new Color32(234, 228, 211, 255));
            caption = MakeStyle(12, FontStyle.Normal, new Color32(229, 229, 209, 255));
            caption.alignment = TextAnchor.MiddleCenter;
        }

        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Max(0.55f, Mathf.Min(Screen.width / 900f, Screen.height / 600f));
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        if (reading != null)
            DrawNote(width, height);
        else if (showingBag)
            DrawBag(width, height);
        else
            DrawBelt(width, height);

        if (Inventory.Instance.HasItem("Фонарик"))
        {
            GUI.Label(new Rect(20f, 20f, 400f, 30f), "Чтобы включить фонарик, нажмите L", hint);
        }

        GUI.matrix = previous;
    }

    private static GUIStyle MakeStyle(int size, FontStyle weight, Color color)
    {
        return new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = weight,
            wordWrap = true,
            normal = { textColor = color }
        };
    }

    private void DrawBelt(float width, float height)
    {
        var items = Inventory.Instance.items;
        const int slots = 4;
        const float size = 40f;
        const float gap = 3f;
        const float panelWidth = slots * size + (slots - 1) * gap + 8f;
        var panel = new Rect((width - panelWidth) * 0.5f, height * 0.875f - 48f, panelWidth, 48f);
        Outline(panel, BeltFill, BeltEdge);
        for (int i = 0; i < slots; i++)
        {
            var slot = new Rect(panel.x + 4f + i * (size + gap), panel.y + 4f, size, size);
            Outline(slot, EmptySlot, BeltEdge);
            if (i < items.Count)
                DrawIcon(slot, items[i], false);
        }
        GUI.Label(new Rect(panel.xMax + 7f, panel.y + 14f, 36f, 20f), "Tab", hint);
    }

    private void DrawBag(float width, float height)
    {
        var panel = new Rect((width - 444f) / 2f, (height - 288f) / 2f + 22f, 444f, 288f);
        Outline(panel, new Color32(23, 31, 32, 225), BeltEdge);
        GUI.Label(new Rect(panel.x + 22f, panel.y + 17f, 320f, 34f), "Инвентарь", title);
        if (GUI.Button(new Rect(panel.xMax - 112f, panel.y + 20f, 92f, 27f), "Закрыть"))
        {
            GoBack();
            return;
        }

        var items = Inventory.Instance.items;
        if (items.Count == 0)
        {
            GUI.Label(new Rect(panel.x + 24f, panel.y + 76f, 300f, 36f), "Пока пусто", hint);
            return;
        }

        var list = new Rect(panel.x + 18f, panel.y + 63f, panel.width - 36f, panel.height - 79f);
        var content = new Rect(0f, 0f, list.width - 18f, items.Count * 58f);
        scroll = GUI.BeginScrollView(list, scroll, content);
        Item selectedNote = null;
        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            if (item == null)
                continue;

            float y = i * 58f;
            DrawIcon(new Rect(0f, y, 51f, 51f), item);
            GUI.Label(new Rect(64f, y, 275f, 25f), item.itemName, body);
            if (string.IsNullOrWhiteSpace(item.noteText))
                GUI.Label(new Rect(64f, y + 24f, content.width - 70f, 28f), item.description, hint);
            else if (GUI.Button(new Rect(content.width - 86f, y + 13f, 76f, 27f), "Читать"))
                selectedNote = item;
        }
        GUI.EndScrollView();
        if (selectedNote != null)
            Read(selectedNote);
    }

    private void DrawNote(float width, float height)
    {
        var panel = new Rect((width - 480f) / 2f, (height - 294f) / 2f, 480f, 294f);
        Frame(panel);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 24f, 430f, 32f), reading.itemName, title);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 73f, 430f, 165f), reading.noteText, body);
        if (GUI.Button(new Rect(panel.xMax - 128f, panel.yMax - 48f, 104f, 28f), "Закрыть"))
            GoBack();
    }

    private void DrawIcon(Rect rect, Item item, bool background = true)
    {
        if (background)
            Fill(rect, SlotColor);
        if (item == null)
            return;
        if (item.icon != null)
            GUI.DrawTexture(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f),
                item.icon.texture, ScaleMode.ScaleToFit);
        else
            GUI.Label(rect, item.itemName, caption);
    }

    private static void Outline(Rect rect, Color background, Color edge)
    {
        Fill(rect, background);
        Fill(new Rect(rect.x, rect.y, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.y + 1f, 1f, rect.height - 2f), edge);
        Fill(new Rect(rect.xMax - 1f, rect.y + 1f, 1f, rect.height - 2f), edge);
    }

    private static void Frame(Rect rect)
    {
        Fill(rect, PanelColor);
        Fill(new Rect(rect.x, rect.y, rect.width, 2f), AccentColor);
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
