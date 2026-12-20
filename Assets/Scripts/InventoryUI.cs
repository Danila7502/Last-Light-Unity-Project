using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class InventorySlot
{
    public Item item;
    public int count;
    
    public InventorySlot(Item item, int count)
    {
        this.item = item;
        this.count = count;
    }
}
public class InventoryUI : MonoBehaviour
{
    public TextMeshProUGUI inventoryText;
    [Header("Звук ачивки")]
    public AudioClip achievementSound;
    private AudioSource audioSource;

    [Header("Звук клика в инвентаре")]
    public AudioClip bagClickSound;      // Клик на "Читать" / "Закрыть" в инвентаре

    [Header("Звук открытия/закрытия меню")]
    public AudioClip menuToggleSound;    // Открытие/закрытие инвентаря и меню паузы

    private AudioSource uiSfxSource;     // Отдельный источник для UI-звуков

    [Header("Звук клика в меню")]
    public AudioClip menuClickSound;
    private AudioSource menuSfxSource;
    private static readonly Color PanelColor = new Color32(23, 31, 32, 248);
    private static readonly Color SlotColor = new Color32(48, 58, 57, 255);
    private static readonly Color AccentColor = new Color32(180, 157, 108, 255);
    private static readonly Color BeltFill = new Color32(18, 26, 27, 125);
    private static readonly Color BeltEdge = new Color32(194, 181, 145, 120);
    private static readonly Color EmptySlot = new Color32(22, 30, 31, 78);
    private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.55f);

    private static InventoryUI instance;
    private PlayerMovement movement;
    private PlayerMovement pausedMovement;
    private Item reading;
    [SerializeField, Range(0,1)] float noteVoiceVolume = .9f;
    private AudioSource narration, fadingNarration;
    private bool narrationStarted;
    private GUIStyle noteBody, cornerHint, objectiveStyle;
    private readonly HashSet<string> readNotes = new HashSet<string>();
    private GeneratorRepair generator;
    private LighthouseLeverPuzzle lighthouse;
    private DoorController garageDoor, lampDoor;
    private HammerManager hammerManager;
    private ExitLockPuzzle exitPuzzle;
    private EndingSequence ending;
    private bool isReadingFromInventory = false;
    private string pendingThoughtOnClose = null;
    private bool showingBag;
    private bool showingPauseMenu;
    private bool showingSettings;
    private bool showingControls;
    private SettingsUI settingsUI;
    private Vector2 scroll;
    private Vector2 noteScroll;

    private string currentAchievement = null;

    private GUIStyle title;
    private GUIStyle hint;
    private GUIStyle body;
    private GUIStyle caption;
    private GUIStyle achievementTitle;
    private GUIStyle achievementText;
    private GUIStyle okButtonStyle;
    private GUIStyle menuTitle;
    private GUIStyle menuButton;
    private GUIStyle controlsText;

    public static bool IsModal => EndingSequence.Running || ExitLockPuzzle.Active || instance != null &&
        (instance.showingBag || instance.reading != null ||
         instance.currentAchievement != null || instance.showingPauseMenu ||
         instance.showingSettings || instance.showingControls);
    private bool IsRepairing => movement != null && !movement.enabled && !IsModal;

    private void Awake()
    {
        instance = this;
        if (inventoryText != null)
            inventoryText.enabled = false;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        menuSfxSource = gameObject.AddComponent<AudioSource>();
        menuSfxSource.playOnAwake = false;
        menuSfxSource.spatialBlend = 0f;

        // Отдельный источник для UI-звуков (клики, открытие меню)
        uiSfxSource = gameObject.AddComponent<AudioSource>();
        uiSfxSource.playOnAwake = false;
        uiSfxSource.spatialBlend = 0f;
        narration = CreateNarrationSource();
        fadingNarration = CreateNarrationSource();

        Inventory.OnAchievementUnlocked += ShowAchievement;
    }

    private void OnDestroy()
    {
        Inventory.OnAchievementUnlocked -= ShowAchievement;
    }

    private void Start()
    {
        movement = FindFirstObjectByType<PlayerMovement>();
        generator = FindFirstObjectByType<GeneratorRepair>();
        lighthouse = FindFirstObjectByType<LighthouseLeverPuzzle>();
        hammerManager = FindFirstObjectByType<HammerManager>();
        exitPuzzle = FindFirstObjectByType<ExitLockPuzzle>();
        ending = FindFirstObjectByType<EndingSequence>();
        foreach (var door in FindObjectsByType<DoorController>(FindObjectsSortMode.None))
        {
            if (door.isLighthouseDoor) lampDoor = door;
            if (door.thoughtId == "door_generator") garageDoor = door;
        }
    }

    private AudioSource CreateNarrationSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.priority = 32;
        return source;
    }

    private void PlayNote(AudioClip clip)
    {
        FadeNote();
        if (!clip) return;
        narration.clip = clip;
        narration.volume = noteVoiceVolume;
        narration.Play();
        narrationStarted = narration.isPlaying;
    }

    private void FadeNote()
    {
        narrationStarted = false;
        if (!narration.clip) return;
        fadingNarration.Stop();
        fadingNarration.clip = null;
        (narration, fadingNarration) = (fadingNarration, narration);
    }

    private string CurrentObjective()
    {
        var bag = Inventory.Instance;
        if (ending && ending.DavidVisible)
            return ending.DavidFound ? "Прочесть записку" : "Найти Дэвида";
        if (exitPuzzle && exitPuzzle.Available)
        {
            if (!exitPuzzle.NeedsPicks) return "Найти Дэвида";
            return exitPuzzle.HasPicks ? "Открыть входную дверь" : "Найти отмычки";
        }
        if (DoorController.isBlackoutActive)
        {
            if (lampDoor && lampDoor.SealedForManualDrive) return "Вернуть свет";
            if (hammerManager && hammerManager.FireLit)
            {
                if (hammerManager.HasHammer)
                    return lampDoor && lampDoor.EnteredAfterBreach ? "Включить лампу маяка" : "Вернуться к лампе";
                return hammerManager.PickupReady ? "Найти молот" : "Вернуться к лампе";
            }
            return StoveFireManager.isSequenceActive ? "Растопить печь" : "Вернуться к лампе";
        }
        if (lighthouse && lighthouse.Solved) return "Найти Дэвида";
        if (generator && generator.IsRunning)
            return bag.HasItem("Ключ от маяка") || (lampDoor && !lampDoor.isLocked)
                ? "Включить лампу маяка" : "Найти ключ от двери к лампе";

        bool garageOpen = garageDoor && !garageDoor.isLocked;
        bool garageAccess = garageOpen || bag.HasItem("Ключ от гаража");
        bool part = generator && (generator.HasPart || generator.PartInstalled);
        bool crowbarFound = bag.HasItem("Лом");
        if (part && garageAccess) return "Починить генератор";
        if (part || (!garageAccess && readNotes.Contains("Note5"))) return "Найти ключ от генератора";
        if (crowbarFound) return "Найти деталь от генератора";
        if (readNotes.Contains("Note4")) return "Найти лом";
        if (readNotes.Contains("Note3") || garageOpen) return "Найти деталь от генератора";
        if (garageAccess) return "Осмотреть генератор";
        return readNotes.Contains("Note1") ? "Осмотреть дом" : "Найти Дэвида";
    }

    private void ShowAchievement(string text)
    {
        if (movement != null && movement.enabled)
        {
            pausedMovement = movement;
            movement.enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        currentAchievement = text;

        if (achievementSound != null && audioSource != null)
            audioSource.PlayOneShot(achievementSound);
    }

    private void CloseAchievement()
    {
        currentAchievement = null;
        if (!IsModal)
            ReleasePlayer();
    }

    public static void Read(Item note)
    {
        Read(note, false, null);
    }

    public static void Read(Item note, bool fromInventory, string thoughtIdToTriggerOnClose = null)
    {
        if (instance == null || note == null || string.IsNullOrWhiteSpace(note.noteText))
            return;

        instance.isReadingFromInventory = fromInventory;
        
        // Запоминаем мысль ТОЛЬКО если это первое чтение (не из инвентаря)
        instance.pendingThoughtOnClose = (!fromInventory && !string.IsNullOrEmpty(thoughtIdToTriggerOnClose)) 
            ? thoughtIdToTriggerOnClose 
            : null;
            
        instance.PausePlayer();
        instance.noteScroll = Vector2.zero;
        instance.reading = note;
        instance.PlayNote(note.noteVoice);
    }

    private void OpenPauseMenu()
    {
        if (IsModal) return;
        PausePlayer();
        showingPauseMenu = true;
        PlayToggleSound();
    }

    private void ClosePauseMenu()
    {
        PlayToggleSound();
        showingPauseMenu = false;
        if (!IsModal)
            ReleasePlayer();
    }

    private void OpenSettings()
    {
        if (IsModal) return;
        PausePlayer();
        showingSettings = true;
        if (settingsUI == null)
            settingsUI = new SettingsUI();
        PlayToggleSound();
    }

    private void CloseSettings()
    {
        showingSettings = false;
        showingPauseMenu = true;
    }

    private void OpenControls()
    {
        if (IsModal) return;
        PausePlayer();
        showingControls = true;
        PlayToggleSound();
    }

    private void CloseControls()
    {
        showingControls = false;
        showingPauseMenu = true;
    }

    private void Update()
    {
        // Continue the fade even when the final cutscene has taken over input.
        if (fadingNarration.clip)
        {
            fadingNarration.volume = Mathf.MoveTowards(fadingNarration.volume, 0f,
                Time.unscaledDeltaTime * Mathf.Max(.01f,noteVoiceVolume) / .2f);
            if (fadingNarration.volume <= 0f)
            {
                fadingNarration.Stop();
                fadingNarration.clip = null;
            }
        }
        if (EndingSequence.Running || ExitLockPuzzle.Active || ExitLockPuzzle.ClosedFrame == Time.frameCount ||
            IsRepairing || KeypadController.IsPanelOpen || KeypadController.ClosedFrame == Time.frameCount ||
            GeneratorWires.ClosedFrame == Time.frameCount)
            return;

        if (reading && narration.clip && currentAchievement == null)
        {
            if (narration.isPlaying) narrationStarted = true;
            else if (narrationStarted && !AudioListener.pause && Application.isFocused)
            {
                GoBack();
                return;
            }
        }
        if (reading && currentAchievement == null && (Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            showingBag = false;
            PlayBagClickSound();
            GoBack();
            return;
        }
        if (currentAchievement != null && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseAchievement();
            return;
        }

        if (showingSettings && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseSettings();
            return;
        }

        if (showingControls && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseControls();
            return;
        }

        if (showingPauseMenu && Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePauseMenu();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && IsModal && currentAchievement == null &&
            !showingPauseMenu && !showingSettings && !showingControls)
        {
            GoBack();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Tab) && reading == null && currentAchievement == null &&
            !showingPauseMenu && !showingSettings && !showingControls)
        {
            if (showingBag)
                GoBack();
            else
            {
                PausePlayer();
                showingBag = true;
                PlayToggleSound();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && !IsModal)
        {
            OpenPauseMenu();
        }
    }

    private void PausePlayer()
    {
        if (IsModal) return;

        if (movement != null && movement.enabled)
        {
            pausedMovement = movement;
            movement.enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void PlayToggleSound()
    {
        if (uiSfxSource != null && menuToggleSound != null)
        {
            uiSfxSource.PlayOneShot(menuToggleSound);
        }
    }

    private void PlayBagClickSound()
    {
        if (uiSfxSource != null && bagClickSound != null)
        {
            uiSfxSource.PlayOneShot(bagClickSound);
        }
    }

    private void GoBack()
    {
        bool wasOpen = reading != null || showingBag;
        Item closedNote = reading;
        if (closedNote)
        {
            readNotes.Add(closedNote.name);
            FadeNote();
        }
        
        // Сохраняем ID мысли перед тем, как обнулить reading
        string thoughtToTrigger = pendingThoughtOnClose;
        
        if (reading != null)
            reading = null;
        else
            showingBag = false;

        // Очищаем отложенную мысль
        pendingThoughtOnClose = null;

        if (wasOpen)
            PlayToggleSound();

        // === НОВОЕ: Запускаем мысль ПОСЛЕ закрытия окна чтения ===
        if (!string.IsNullOrEmpty(thoughtToTrigger))
        {
            ThoughtsManager.TriggerThought(thoughtToTrigger);
        }

        if (closedNote && EndingSequence.NoteClosed(closedNote)) return;
        if (!IsModal) ReleasePlayer();
    }

    private void ReleasePlayer()
    {
        if (pausedMovement == null) return;

        pausedMovement.enabled = true;
        pausedMovement = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        if (instance != this) return;
        if (narration) narration.Stop();
        if (fadingNarration) fadingNarration.Stop();
        reading = null;
        showingBag = false;
        showingPauseMenu = false;
        showingSettings = false;
        showingControls = false;
        currentAchievement = null;
        ReleasePlayer();
        instance = null;
    }

    private void OnGUI()
    {
        if (Inventory.Instance == null || IsRepairing || ExitLockPuzzle.Active || EndingSequence.Running)
            return;

        if (title == null)
            CreateStyles();

        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Max(0.55f, Mathf.Min(Screen.width / 900f, Screen.height / 600f));
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        if (showingPauseMenu || showingSettings || showingControls)
        {
            Color prev = GUI.color;
            GUI.color = DimColor;
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        if (currentAchievement != null)
            DrawAchievement(width, height);
        else if (reading != null)
            DrawNote(width, height);
        else if (showingBag)
            DrawBag(width, height);
        else if (showingSettings)
            settingsUI.DrawSettings(width, height, CloseSettings);
        else if (showingControls)
            DrawControls(width, height);
        else if (showingPauseMenu)
            DrawPauseMenu(width, height);
        else
            DrawBelt(width, height);

        if (!showingPauseMenu && !showingSettings && !showingControls)
        {
            float hintY = 20f;

            if (Inventory.Instance.HasItem("Фонарик"))
            {
                FlashlightManager flash = FindFirstObjectByType<FlashlightManager>();
                string flashText = (flash != null && flash.isTurnedOn)
                    ? "Чтобы выключить фонарик, нажмите L"
                    : "Чтобы включить фонарик, нажмите L";

                GUI.Label(new Rect(20f, hintY, 400f, 30f), flashText, hint);
                hintY += 30f;
            }

            CrowbarManager crowbar = FindFirstObjectByType<CrowbarManager>();
            if (Inventory.Instance.HasItem("Лом") && crowbar != null)
            {
                string crowbarText = crowbar.IsEquipped
                    ? "Чтобы убрать лом, нажмите J"
                    : "Чтобы взять лом в руку, нажмите J";

                GUI.Label(new Rect(20f, hintY, 400f, 30f), crowbarText, hint);
                hintY += 30f;
            }
            if (crowbar && crowbar.TryGetComponent(out HammerManager hammer) && hammer.HasHammer)
            {
                GUI.Label(new Rect(20f, hintY, 400f, 30f), hammer.EquipHint, hint);
            }
        }

        if (!IsModal)
        {
            GUI.Label(new Rect(width - 220f, 5f, 206f, 22f), "Esc — меню", cornerHint);
            GUI.Label(new Rect(width - 374f, 28f, 360f, 24f), CurrentObjective(), objectiveStyle);
        }

        GUI.matrix = previous;
    }

    private void DrawPauseMenu(float width, float height)
    {
        float panelW = 380f;
        float panelH = 390f;
        var panel = new Rect((width - panelW) / 2f, (height - panelH) / 2f, panelW, panelH);

        Outline(panel, PanelColor, AccentColor);

        GUI.Label(new Rect(panel.x, panel.y + 18f, panel.width, 40f), "Меню", menuTitle);

        float buttonWidth = panel.width - 48f;
        float buttonHeight = 44f;
        float buttonStartY = panel.y + 75f;
        float buttonGap = 10f;

        if (MenuButton("Продолжить", new Rect(panel.x + 24f, buttonStartY, buttonWidth, buttonHeight)))
            ClosePauseMenu();

        if (MenuButton("Настройки", new Rect(panel.x + 24f, buttonStartY + (buttonHeight + buttonGap), buttonWidth, buttonHeight)))
        {
            showingPauseMenu = false;
            OpenSettings();
        }

        if (MenuButton("Управление", new Rect(panel.x + 24f, buttonStartY + (buttonHeight + buttonGap) * 2, buttonWidth, buttonHeight)))
        {
            showingPauseMenu = false;
            OpenControls();
        }

        if (MenuButton("Начать сначала", new Rect(panel.x + 24f, buttonStartY + (buttonHeight + buttonGap) * 3, buttonWidth, buttonHeight)))
            RestartGame();

        if (MenuButton("Выйти в главное меню", new Rect(panel.x + 24f, buttonStartY + (buttonHeight + buttonGap) * 4, buttonWidth, buttonHeight)))
            ExitToMainMenu();
    }

    private void DrawControls(float width, float height)
    {
        float panelW = 420f;
        float panelH = 380f;
        var panel = new Rect((width - panelW) / 2f, (height - panelH) / 2f, panelW, panelH);

        Outline(panel, PanelColor, AccentColor);

        GUI.Label(new Rect(panel.x, panel.y + 18f, panel.width, 40f), "Управление", menuTitle);

        Color prev = GUI.color;
        GUI.color = AccentColor;
        GUI.DrawTexture(new Rect(panel.x + 40f, panel.y + 62f, panel.width - 80f, 2f), Texture2D.whiteTexture);
        GUI.color = prev;

        string controlsTextStr =
            "W A S D — Движение\n" +
            "Мышь — Осмотреться\n" +
            "E — Взаимодействовать\n" +
            "Tab — Инвентарь\n" +
            "Shift — Присесть\n" +
            "Пробел — Прыгнуть\n" +
            "L — Фонарь\n" +
            "J — Взять/убрать лом\n" +
            "H — Молот, ЛКМ — удар\n" +
            "Esc — Меню паузы";

        GUI.Label(new Rect(panel.x + 30f, panel.y + 80f, panel.width - 60f, 220f), controlsTextStr, controlsText);

        float buttonWidth = 120f;
        float buttonHeight = 40f;
        var backButton = new Rect(panel.x + (panel.width - buttonWidth) / 2f, panel.yMax - 55f, buttonWidth, buttonHeight);
        if (MenuButton("Назад", backButton))
            CloseControls();
    }

    private bool MenuButton(string label, Rect rect)
    {
        bool isHovered = rect.Contains(Event.current.mousePosition);
        Color bg = isHovered ? new Color32(62, 74, 73, 255) : SlotColor;
        Color edge = isHovered ? Color.white : AccentColor;

        Outline(rect, bg, edge);
        GUI.Label(rect, label, menuButton);

        if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
        {
            Event.current.Use();
            // Проигрываем звук клика
            if (menuSfxSource != null && menuClickSound != null)
            {
                menuSfxSource.PlayOneShot(menuClickSound);
            }
            return true;
        }

        return false;
    }

    private void RestartGame()
    {
        ThoughtsManager.ResetAllThoughts();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ExitToMainMenu()
    {
        ThoughtsManager.ResetAllThoughts();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private static void Outline(Rect rect, Color background, Color edge)
    {
        Fill(rect, background);
        Fill(new Rect(rect.x, rect.y, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.y + 1f, 1f, rect.height - 2f), edge);
        Fill(new Rect(rect.xMax - 1f, rect.y + 1f, 1f, rect.height - 2f), edge);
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

    private void DrawAchievement(float width, float height)
    {
        float panelW = 420f;
        float panelH = 240f;
        var panel = new Rect((width - panelW) / 2f, (height - panelH) / 2f, panelW, panelH);

        Frame(panel);
        Outline(panel, PanelColor, AccentColor);

        GUI.Label(new Rect(panel.x + 20f, panel.y + 20f, panel.width - 40f, 35f), "АЧИВКА ПОЛУЧЕНА!", achievementTitle);
        Fill(new Rect(panel.x + 40f, panel.y + 60f, panel.width - 80f, 2f), AccentColor);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 75f, panel.width - 40f, 100f), currentAchievement, achievementText);

        float btnW = 120f, btnH = 40f;
        var btnRect = new Rect(panel.x + (panel.width - btnW) / 2f, panel.yMax - 55f, btnW, btnH);

        Fill(btnRect, SlotColor);
        Outline(btnRect, SlotColor, AccentColor);

        if (GUI.Button(btnRect, "", GUIStyle.none))
            CloseAchievement();

        GUI.Label(btnRect, "ОК", okButtonStyle);
    }

    private void DrawBelt(float width, float height)
    {
        var hotbarItems = GetHotbarSlots(); // <-- ИСПОЛЬЗУЕМ НОВЫЙ МЕТОД
        const int slots = 10;
        const float size = 40f;
        const float gap = 3f;
        const float panelWidth = slots * size + (slots - 1) * gap + 8f;
        var panel = new Rect((width - panelWidth) * 0.5f, height * 0.92f - 48f, panelWidth, 48f);

        Outline(panel, BeltFill, BeltEdge);

        for (int i = 0; i < slots; i++)
        {
            var slot = new Rect(panel.x + 4f + i * (size + gap), panel.y + 4f, size, size);
            Outline(slot, EmptySlot, BeltEdge);
            
            if (i < hotbarItems.Count)
            {
                DrawIcon(slot, hotbarItems[i].item, false);
                
                // Если количество > 1, показываем xN в правом нижнем углу ячейки
                if (hotbarItems[i].count > 1)
                {
                    GUI.Label(new Rect(slot.xMax - 18f, slot.yMax - 14f, 18f, 14f), 
                        "x" + hotbarItems[i].count, caption);
                }
            }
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
            PlayBagClickSound();
            GoBack();
            return;
        }

        var detailedItems = GetDetailedSlots(); // <-- ИСПОЛЬЗУЕМ НОВЫЙ МЕТОД
        
        if (detailedItems.Count == 0)
        {
            GUI.Label(new Rect(panel.x + 24f, panel.y + 76f, 300f, 36f), "Пока пусто", hint);
            return;
        }

        var list = new Rect(panel.x + 18f, panel.y + 63f, panel.width - 36f, panel.height - 79f);
        var content = new Rect(0f, 0f, list.width - 18f, detailedItems.Count * 58f);

        scroll = GUI.BeginScrollView(list, scroll, content);

        Item selectedNote = null;
        for (int i = 0; i < detailedItems.Count; i++)
        {
            InventorySlot slotData = detailedItems[i];
            if (slotData.item == null) continue;

            float y = i * 58f;
            DrawIcon(new Rect(0f, y, 51f, 51f), slotData.item);
            
            // В полном инвентаре для записок и ключей количество всегда 1, 
            // но для изоленты/таблеток покажем xN, если нужно
            string displayName = slotData.item.itemName;
            if (slotData.count > 1)
                displayName += $"  x{slotData.count}";
            
            GUI.Label(new Rect(64f, y, 275f, 25f), displayName, body);

            if (string.IsNullOrWhiteSpace(slotData.item.noteText))
            {
                GUI.Label(new Rect(64f, y + 24f, content.width - 70f, 28f), slotData.item.description, hint);
            }
            else if (GUI.Button(new Rect(content.width - 86f, y + 13f, 76f, 27f), "Читать"))
            {
                PlayBagClickSound();
                selectedNote = slotData.item;
            }    
        }

        GUI.EndScrollView();

        if (selectedNote != null)
            Read(selectedNote, true);
    }

    private void DrawNote(float width, float height)
    {
        float panelW = Mathf.Min(width - 32f, 550f);
        float panelH = Mathf.Min(height - 32f, 435f);
        var panel = new Rect((width - panelW) / 2f, (height - panelH) / 2f, panelW, panelH);
        Frame(panel);

        GUI.Label(new Rect(panel.x + 24f, panel.y + 24f, panelW - 48f, 32f), reading.itemName, title);

        float contentTop = panel.y + 70f;
        float contentHeight = panelH - 130f;
        var scrollViewArea = new Rect(panel.x + 24f, contentTop, panelW - 48f, contentHeight);

        float estimatedTextHeight = Mathf.Max(contentHeight,
            noteBody.CalcHeight(new GUIContent(reading.noteText), scrollViewArea.width - 18f) + 10f);
        var contentArea = new Rect(0f, 0f, scrollViewArea.width - 18f, estimatedTextHeight);

        noteScroll = GUI.BeginScrollView(scrollViewArea, noteScroll, contentArea);
        GUI.Label(new Rect(0f, 0f, contentArea.width, contentArea.height), reading.noteText, noteBody);
        GUI.EndScrollView();

        if (GUI.Button(new Rect(panel.xMax - 128f, panel.yMax - 48f, 104f, 28f), "Закрыть"))
        {
            PlayBagClickSound();
            GoBack();
        }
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

    /// <summary>
    /// Возвращает список уникальных предметов с их количеством.
    /// Стакаемые предметы группируются, неstackable — показываются по одному.
    /// </summary>
    // === ВСПОМОГАТЕЛЬНЫЕ ПРОВЕРКИ ===
    private bool IsNote(Item item) => item != null && !string.IsNullOrWhiteSpace(item.noteText);
    private bool IsKey(Item item) => item != null && item.itemName.Contains("Ключ");

    /// <summary>
    /// Слоты для ПОЯСА (10 слотов на экране). 
    /// Здесь ВСЕ записки и ВСЕ ключи группируются в один слот каждый.
    /// </summary>
    private List<InventorySlot> GetHotbarSlots()
    {
        var result = new List<InventorySlot>();
        int noteCount = 0;
        int keyCount = 0;
        Item firstNote = null;
        Item firstKey = null;

        foreach (var item in Inventory.Instance.items)
        {
            if (item == null) continue;

            if (IsNote(item))
            {
                noteCount++;
                if (firstNote == null) firstNote = item; // Запоминаем первую записку для иконки/текста
            }
            else if (IsKey(item))
            {
                keyCount++;
                if (firstKey == null) firstKey = item;
            }
            else
            {
                // Для всех остальных предметов (изолента, таблетки и т.д.) работает обычная стакаемость
                InventorySlot existing = result.Find(s => s.item.itemName == item.itemName);
                if (existing != null && item.isStackable)
                {
                    existing.count++;
                }
                else
                {
                    result.Add(new InventorySlot(item, 1));
                }
            }
        }

        // Добавляем сгруппированные записки и ключи в конец списка (или можно в начало, поменяв порядок)
        if (noteCount > 0 && firstNote != null)
            result.Add(new InventorySlot(firstNote, noteCount));
            
        if (keyCount > 0 && firstKey != null)
            result.Add(new InventorySlot(firstKey, keyCount));

        return result;
    }

    /// <summary>
    /// Слоты для ПОЛНОГО ИНВЕНТАРЯ (окно по Tab).
    /// Здесь записки и ключи отображаются ПО ОТДЕЛЬНОСТИ, а остальные предметы стакаются.
    /// </summary>
    private List<InventorySlot> GetDetailedSlots()
    {
        var result = new List<InventorySlot>();

        // 1. Сначала добавляем ВСЕ записки по отдельности
        foreach (var item in Inventory.Instance.items)
        {
            if (IsNote(item))
            {
                result.Add(new InventorySlot(item, 1));
            }
        }

        // 2. Затем добавляем ВСЕ ключи по отдельности
        foreach (var item in Inventory.Instance.items)
        {
            if (IsKey(item))
            {
                result.Add(new InventorySlot(item, 1));
            }
        }

        // 3. Все остальные предметы добавляем с обычной логикой стаков (изолента x2, таблетки x3 и т.д.)
        foreach (var item in Inventory.Instance.items)
        {
            if (item == null || IsNote(item) || IsKey(item)) continue; // Пропускаем уже добавленные

            InventorySlot existing = result.Find(s => s.item.itemName == item.itemName);
            if (existing != null && item.isStackable)
            {
                existing.count++;
            }
            else
            {
                result.Add(new InventorySlot(item, 1));
            }
        }

        return result;
    }

    private void CreateStyles()
    {
        title = MakeStyle(21, FontStyle.Bold, new Color32(237, 227, 202, 255));
        hint = MakeStyle(14, FontStyle.Normal, new Color32(187, 188, 169, 255));
        body = MakeStyle(17, FontStyle.Normal, new Color32(234, 228, 211, 255));
        noteBody = new GUIStyle(body) { fontSize = 16 };
        cornerHint = new GUIStyle(hint) { alignment = TextAnchor.MiddleRight };
        objectiveStyle = new GUIStyle(noteBody) { alignment = TextAnchor.MiddleRight };
        caption = MakeStyle(12, FontStyle.Normal, new Color32(229, 229, 209, 255));
        caption.alignment = TextAnchor.MiddleCenter;

        achievementTitle = new GUIStyle(title) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
        achievementText = new GUIStyle(body) { fontSize = 19, alignment = TextAnchor.MiddleCenter };
        okButtonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color32(237, 227, 202, 255) },
            hover = { textColor = new Color32(180, 157, 108, 255) }
        };

        menuTitle = new GUIStyle(title)
        {
            fontSize = 30,
            alignment = TextAnchor.MiddleCenter
        };

        menuButton = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color32(237, 227, 202, 255) }
        };

        controlsText = new GUIStyle(body)
        {
            fontSize = 17,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft
        };
    }
}
