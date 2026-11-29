using UnityEngine;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public TextMeshProUGUI inventoryText;
    [Header("Звук ачивки")]
    public AudioClip achievementSound;  // Перетащи сюда звук в Инспекторе
    private AudioSource audioSource;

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
    private Vector2 noteScroll; // Для прокрутки записок
    
    // Текст текущей ачивки (null = панель скрыта)
    private string currentAchievement = null;

    private GUIStyle title;
    private GUIStyle hint;
    private GUIStyle body;
    private GUIStyle caption;
    private GUIStyle achievementTitle;
    private GUIStyle achievementText;
    private GUIStyle okButtonStyle;

    public static bool IsModal => instance != null && (instance.showingBag || instance.reading != null || instance.currentAchievement != null);
    private bool IsRepairing => movement != null && !movement.enabled && !IsModal;

    private void Awake()
    {
        instance = this;
        if (inventoryText != null)
            inventoryText.enabled = false;

        // Настройка звука ачивки
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        Inventory.OnAchievementUnlocked += ShowAchievement;
    }

    private void OnDestroy()
    {
        Inventory.OnAchievementUnlocked -= ShowAchievement;
    }

    private void Start() 
    {
        movement = FindFirstObjectByType<PlayerMovement>();
    }

    private void ShowAchievement(string text)
    {
        // Показываем курсор и ставим на паузу
        if (movement != null && movement.enabled)
        {
            pausedMovement = movement;
            movement.enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        currentAchievement = text;
        
        // Проигрываем звук ачивки
        if (achievementSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(achievementSound);
        }
    }

    private void CloseAchievement()
    {
        currentAchievement = null;
        if (!IsModal)
            ReleasePlayer();
    }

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

        // Закрытие ачивки по Escape
        if (currentAchievement != null && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseAchievement();
            return;
        }

        // Закрытие записки/рюкзака по Escape
        if (Input.GetKeyDown(KeyCode.Escape) && IsModal && currentAchievement == null)
            GoBack();
        // Открытие/закрытие рюкзака по Tab
        else if (Input.GetKeyDown(KeyCode.Tab) && reading == null && currentAchievement == null)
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
        currentAchievement = null;
        ReleasePlayer();
        instance = null;
    }

    private void OnGUI()
    {
        if (Inventory.Instance == null || IsRepairing)
            return;

        // Инициализация стилей
        if (title == null)
        {
            title = MakeStyle(21, FontStyle.Bold, new Color32(237, 227, 202, 255));
            hint = MakeStyle(14, FontStyle.Normal, new Color32(187, 188, 169, 255));
            body = MakeStyle(17, FontStyle.Normal, new Color32(234, 228, 211, 255));
            caption = MakeStyle(12, FontStyle.Normal, new Color32(229, 229, 209, 255));
            caption.alignment = TextAnchor.MiddleCenter;

            // Стили для панели ачивки
            achievementTitle = new GUIStyle(title)
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter
            };
            achievementText = new GUIStyle(body)
            {
                fontSize = 19,
                alignment = TextAnchor.MiddleCenter
            };
            okButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color32(237, 227, 202, 255) },
                hover = { textColor = new Color32(180, 157, 108, 255) }
            };
        }

        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Max(0.55f, Mathf.Min(Screen.width / 900f, Screen.height / 600f));
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        // Приоритет отрисовки: Ачивка > Записка > Рюкзак > Пояс
        if (currentAchievement != null)
            DrawAchievement(width, height);
        else if (reading != null)
            DrawNote(width, height);
        else if (showingBag)
            DrawBag(width, height);
        else
            DrawBelt(width, height);

                // --- УМНЫЕ ПОДСКАЗКИ ДЛЯ ИНСТРУМЕНТОВ ---
        float hintY = 20f; 

        // 1. Логика для Фонарика
        if (Inventory.Instance.HasItem("Фонарик"))
        {
            FlashlightManager flash = FindFirstObjectByType<FlashlightManager>();
            string flashText = (flash != null && flash.isTurnedOn) 
                ? "Чтобы выключить фонарик, нажмите L" 
                : "Чтобы включить фонарик, нажмите L";
            
            GUI.Label(new Rect(20f, hintY, 400f, 30f), flashText, hint);
            hintY += 30f;
        }

        // 2. Логика для Лома
        CrowbarManager crowbar = FindFirstObjectByType<CrowbarManager>();
        if (Inventory.Instance.HasItem("Лом") && crowbar != null)
        {
            string crowbarText = crowbar.IsEquipped 
                ? "Чтобы убрать лом, нажмите J" 
                : "Чтобы взять лом в руку, нажмите J";
            
            GUI.Label(new Rect(20f, hintY, 400f, 30f), crowbarText, hint);
        }
        // ----------------------------------------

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

    // === ПАНЕЛЬ АЧИВКИ ===
    private void DrawAchievement(float width, float height)
    {
        float panelW = 420f;
        float panelH = 240f;
        var panel = new Rect((width - panelW) / 2f, (height - panelH) / 2f, panelW, panelH);

        // Фон и рамка в стиле других панелей
        Frame(panel);
        Outline(panel, PanelColor, AccentColor);

        // Заголовок
        GUI.Label(new Rect(panel.x + 20f, panel.y + 20f, panel.width - 40f, 35f), "АЧИВКА ПОЛУЧЕНА!", achievementTitle);

        // Декоративная линия под заголовком
        Fill(new Rect(panel.x + 40f, panel.y + 60f, panel.width - 80f, 2f), AccentColor);

        // Текст ачивки
        GUI.Label(new Rect(panel.x + 20f, panel.y + 75f, panel.width - 40f, 100f), currentAchievement, achievementText);

        // Кнопка ОК
        float btnW = 120f;
        float btnH = 40f;
        var btnRect = new Rect(panel.x + (panel.width - btnW) / 2f, panel.yMax - 55f, btnW, btnH);

        // Фон кнопки
        Fill(btnRect, SlotColor);
        Outline(btnRect, SlotColor, AccentColor);

        // Невидимая кнопка для клика
        if (GUI.Button(btnRect, "", GUIStyle.none))
        {
            CloseAchievement();
        }

        // Текст кнопки
        GUI.Label(btnRect, "ОК", okButtonStyle);
    }
    // =======================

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
            if (item == null) continue;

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
        float panelW = 480f;
        float panelH = 380f; // Увеличили высоту панели
        var panel = new Rect((width - panelW) / 2f, (height - panelH) / 2f, panelW, panelH);
        Frame(panel);
        
        // Заголовок
        GUI.Label(new Rect(panel.x + 24f, panel.y + 24f, panelW - 48f, 32f), reading.itemName, title);
        
        // Область для прокрутки текста
        float contentTop = panel.y + 70f;
        float contentHeight = panelH - 130f; // Оставляем место для кнопки внизу
        var scrollViewArea = new Rect(panel.x + 24f, contentTop, panelW - 48f, contentHeight);
        
        // Примерная высота текста (можно настроить)
        float estimatedTextHeight = Mathf.Max(contentHeight, reading.noteText.Length * 0.6f);
        var contentArea = new Rect(0f, 0f, scrollViewArea.width - 18f, estimatedTextHeight);
        
        noteScroll = GUI.BeginScrollView(scrollViewArea, noteScroll, contentArea);
        GUI.Label(new Rect(0f, 0f, contentArea.width, contentArea.height), reading.noteText, body);
        GUI.EndScrollView();
        
        // Кнопка "Закрыть"
        if (GUI.Button(new Rect(panel.xMax - 128f, panel.yMax - 48f, 104f, 28f), "Закрыть"))
            GoBack();
    }

    private void DrawIcon(Rect rect, Item item, bool background = true)
    {
        if (background)
            Fill(rect, SlotColor);
            
        if (item == null) return;
        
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