using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
 
public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] private Font menuFont;
    [SerializeField] private string gameplayScene = "Main";
    [SerializeField] private Shader mistShader;
    [SerializeField] private VideoClip arrivalClip;
    [SerializeField] private AudioClip arrivalAmbience;

    // === АУДИО ===
    [Header("Аудио")]
    [SerializeField] private AudioClip menuMusic;        // Фоновая музыка меню
    [SerializeField] private AudioClip clickSound;       // Звук нажатия на кнопку
    [Range(0f, 1f)] [SerializeField] private float menuMusicVolume = 0.3f;
    [Range(0f, 1f)] [SerializeField] private float clickVolume = 0.7f;
    [SerializeField] private float musicFadeDuration = 1.5f;

    private enum Page { Home, Settings, Controls, Quit }
    private Page page;
    private AsyncOperation loading;
    private Texture2D scrim;
    private Mesh mistMesh;
    private Material mistMaterial;
    private GUIStyle title;
    private GUIStyle subtitle;
    private GUIStyle body;
    private GUIStyle button;
    private GUIStyle buttonHover;    // Стиль для наведённой кнопки (жирный)
    private bool focusFirst = true;
    private ArrivalOpening arrival;
    private const float ColumnWidth = 385f;
    
    private static readonly Color TextColor = new Color(0.91f, 0.93f, 0.89f);
    private static readonly Color Muted = new Color(0.67f, 0.75f, 0.75f);
    private static readonly Color MistGreen = new Color(0.68f, 0.81f, 0.77f);

    // === АУДИО-КОМПОНЕНТЫ ===
    private AudioSource musicSource;
    private AudioSource sfxSource;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetupAudio();

        if (mistShader != null)
            CreateSeaMist();
            
        scrim = new Texture2D(64, 1, TextureFormat.RGBA32, false);
        scrim.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < scrim.width; i++)
        {
            float alpha = 0.95f * (1f - Mathf.SmoothStep(0f, 1f, i / (scrim.width - 1f)));
            scrim.SetPixel(i, 0, new Color(0.055f, 0.087f, 0.11f, alpha));
        }
        scrim.Apply(false, true);
    }

    private void SetupAudio()
    {
        // Фоновая музыка (зацикленная)
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = menuMusicVolume;
        if (menuMusic != null)
        {
            musicSource.clip = menuMusic;
            musicSource.Play();
        }

        // Источник для звуков интерфейса (только клик)
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    private void CreateSeaMist()
    {
        float[] heights = { 2f, 5.8f, 9.5f, 13.5f, 17.5f };
        var vertices = new Vector3[heights.Length * 4];
        var uvs = new Vector2[vertices.Length];
        var triangles = new int[heights.Length * 6];
        for (int i = 0; i < heights.Length; i++)
        {
            int vertex = i * 4;
            float y = heights[i];
            vertices[vertex] = new Vector3(-112f, y, -112f);
            vertices[vertex + 1] = new Vector3(72f, y, -112f);
            vertices[vertex + 2] = new Vector3(72f, y, 52f);
            vertices[vertex + 3] = new Vector3(-112f, y, 52f);
            uvs[vertex + 1] = Vector2.right;
            uvs[vertex + 2] = Vector2.one;
            uvs[vertex + 3] = Vector2.up;
            int face = i * 6;
            triangles[face] = triangles[face + 3] = vertex;
            triangles[face + 1] = vertex + 1;
            triangles[face + 2] = triangles[face + 4] = vertex + 2;
            triangles[face + 5] = vertex + 3;
        }

        mistMesh = new Mesh { name = "Морской туман в меню", vertices = vertices, uv = uvs, triangles = triangles };
        mistMaterial = new Material(mistShader);
        var mist = new GameObject("Полосы морского тумана");
        mist.transform.SetParent(transform, false);
        mist.AddComponent<MeshFilter>().sharedMesh = mistMesh;
        var renderer = mist.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mistMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void OnGUI()
    {
        if (arrival != null)
            return;

        if (title == null)
            CreateStyles();

        Rect safeArea = Screen.safeArea;
        float scale = Mathf.Min(safeArea.height / 760f, safeArea.width / 800f);
        Matrix4x4 previous = GUI.matrix;
        var origin = new Vector3(safeArea.xMin, Screen.height - safeArea.yMax, 0f);
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));
        float width = safeArea.width / scale;
        float height = safeArea.height / scale;
        float left = width * 0.14f;
        GUI.DrawTexture(new Rect(0f, 0f, Mathf.Max(width * 0.69f, left + ColumnWidth + 105f), height), scrim);

        GUI.Label(new Rect(left, height * 0.14f, ColumnWidth + 500f, 90f), "The Last Light", title);
        Fill(new Rect(left, height * 0.14f + 96f, 58f, 2f), MistGreen);

        GUILayout.BeginArea(new Rect(left, height * 0.14f + 130f, ColumnWidth, height * 0.76f));
        if (loading != null)
            GUILayout.Label("Загрузка острова…", subtitle);
        else
            DrawPage();
        GUILayout.EndArea();
        GUI.matrix = previous;

        if (loading == null && page != Page.Home && Event.current.type == EventType.KeyDown &&
            Event.current.keyCode == KeyCode.Escape)
        {
            SetPage(Page.Home);
            Event.current.Use();
        }
    }

    private void DrawPage()
    {
        switch (page)
        {
            case Page.Home:
                if (MenuButton("Начать игру")) StartGame();
                if (MenuButton("Настройки")) SetPage(Page.Settings);
                if (MenuButton("Управление")) SetPage(Page.Controls);
                if (MenuButton("Выход")) SetPage(Page.Quit);
                break;
            case Page.Settings:
                DrawSettings();
                break;
            case Page.Controls:
                GUILayout.Label("Управление", subtitle);
                GUILayout.Label("W A S D   Движение\nМышь   Осмотреться\nE   Взаимодействовать\nTab   Инвентарь\nShift   Присесть\nПробел   Прыгнуть\nL   Фонарь", body);
                GUILayout.Space(12f);
                if (MenuButton("Назад")) SetPage(Page.Home);
                break;
            case Page.Quit:
                GUILayout.Label("Выйти из игры?", subtitle);
                if (MenuButton("Назад")) SetPage(Page.Home);
                if (MenuButton("Выйти")) QuitGame();
                break;
        }

        if (focusFirst && Event.current.type == EventType.Repaint)
        {
            GUI.FocusControl(page == Page.Home ? "Начать игру" : "Назад");
            focusFirst = false;
        }
    }

    private void DrawSettings()
    {
        GUILayout.Label("Настройки", subtitle);
        float volume = Slider("Общая громкость", GameSettings.Volume, 0f, 1f);
        if (!Mathf.Approximately(volume, GameSettings.Volume))
            GameSettings.SetVolume(volume);

        float sensitivity = Slider("Чувствительность мыши", GameSettings.Sensitivity, 0.4f, 2.5f);
        if (!Mathf.Approximately(sensitivity, GameSettings.Sensitivity))
            GameSettings.SetSensitivity(sensitivity);

        GUILayout.Space(14f);
        if (MenuButton(GameSettings.FullScreen ? "Экран   /   Полноэкранный" : "Экран   /   Оконный"))
            GameSettings.SetFullScreen(!GameSettings.FullScreen);
        string[] levels = QualitySettings.names;
        if (levels.Length > 0 && MenuButton("Графика   /   " + levels[GameSettings.Quality]))
            GameSettings.SetQuality((GameSettings.Quality + 1) % levels.Length);
        if (MenuButton("Назад")) SetPage(Page.Home);
    }

    private float Slider(string label, float value, float min, float max)
    {
        GUILayout.Label($"{label}    {Mathf.RoundToInt(value * 100f)}%", body);
        return GUILayout.HorizontalSlider(value, min, max, GUILayout.Height(15f));
    }

    private bool MenuButton(string label)
    {
        // Получаем прямоугольник кнопки на основе базового стиля (для стабильности макета)
        Rect row = GUILayoutUtility.GetRect(GUIContent.none, button, GUILayout.Height(48f), GUILayout.ExpandWidth(true));
        
        // Проверяем наведение и фокус
        bool isHovered = row.Contains(Event.current.mousePosition);
        bool isFocused = GUI.GetNameOfFocusedControl() == label;
        bool highlighted = isHovered || isFocused;

        // Используем жирный стиль только если кнопка подсвечена
        GUIStyle currentStyle = highlighted ? buttonHover : button;

        GUI.SetNextControlName(label);
        bool clicked = GUI.Button(row, label, currentStyle);

        // Звук клика
        if (clicked)
        {
            PlayClickSound();
        }

        // Рисуем декоративные линии (как в оригинале)
        if (Event.current.type == EventType.Repaint)
        {
            Fill(new Rect(row.x, row.y + 8f, highlighted ? 3f : 1f, row.height - 16f), highlighted ? MistGreen : Muted);
            Fill(new Rect(row.x, row.yMax - 1f, row.width, 1f), new Color(0.68f, 0.81f, 0.77f, 0.22f));
        }
        
        return clicked;
    }

    private void PlayClickSound()
    {
        if (sfxSource != null && clickSound != null)
        {
            sfxSource.PlayOneShot(clickSound, clickVolume);
        }
    }

    private void SetPage(Page next)
    {
        if (page == Page.Settings)
            PlayerPrefs.Save();
        page = next;
        focusFirst = true;
    }

    private void StartGame()
    {
        PlayerPrefs.Save();

        if (musicSource != null && musicSource.isPlaying)
        {
            StartCoroutine(FadeOutMusicAndStart());
            return;
        }

        BeginGameLoad();
    }

    private IEnumerator FadeOutMusicAndStart()
    {
        float startVolume = musicSource.volume;
        float elapsed = 0f;
        while (elapsed < musicFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / musicFadeDuration;
            musicSource.volume = Mathf.Lerp(startVolume, 0f, t);
            yield return null;
        }
        musicSource.Stop();
        BeginGameLoad();
    }

    private void BeginGameLoad()
    {
        if (arrivalClip != null)
        {
            arrival = gameObject.AddComponent<ArrivalOpening>();
            arrival.Begin(arrivalClip, arrivalAmbience, menuFont, LoadIsland);
            return;
        }

        LoadIsland();
    }

    private void LoadIsland()
    {
        loading = SceneManager.LoadSceneAsync(gameplayScene, LoadSceneMode.Single);
    }

    private void QuitGame()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CreateStyles()
    {
        title = new GUIStyle(GUI.skin.label)
        {
            font = menuFont, fontSize = 67, fontStyle = FontStyle.Bold, normal = { textColor = TextColor }
        };
        subtitle = new GUIStyle(GUI.skin.label)
        {
            font = menuFont, fontSize = 29, fontStyle = FontStyle.Bold, normal = { textColor = TextColor }
        };
        body = new GUIStyle(GUI.skin.label)
        {
            font = menuFont, fontSize = 17, normal = { textColor = Muted }, padding = new RectOffset(1, 1, 5, 5)
        };
        
        // Базовый стиль кнопки
        button = new GUIStyle
        {
            font = menuFont, 
            fontSize = 21, 
            fontStyle = FontStyle.Normal, 
            alignment = TextAnchor.MiddleLeft, 
            padding = new RectOffset(18, 8, 0, 0),
            normal = { textColor = TextColor }, 
            hover = { textColor = MistGreen },
            active = { textColor = Color.white }, 
            focused = { textColor = MistGreen }
        };
        
        // Стиль при наведении: НАСЛЕДУЕТ все размеры от button, чтобы не было скачков макета!
        // Меняем только жирность и базовый цвет текста
        buttonHover = new GUIStyle(button)
        {
            fontStyle = FontStyle.Bold,
            normal = { textColor = MistGreen },
            hover = { textColor = MistGreen },
            focused = { textColor = MistGreen }
        };
    }

    private static void Fill(Rect area, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void OnDestroy()
    {
        Destroy(scrim);
        Destroy(mistMesh);
        Destroy(mistMaterial);
    }
}