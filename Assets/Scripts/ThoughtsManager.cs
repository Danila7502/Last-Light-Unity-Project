using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ThoughtsManager : MonoBehaviour
{
    [System.Serializable]
    public class Thought
    {
        public string id;           // Уникальный ID (например, "arrival_dark")
        [TextArea(2, 4)] 
        public string text;         // Сам текст мысли
        public float typeSpeed = 0.05f;  // Скорость появления букв (секунд на букву)
        public float displayTime = 4f;   // Сколько секунд показывать после полного появления
        public float fadeInTime = 0.5f;  // Время плавного появления
        public float fadeOutTime = 0.8f; // Время плавного исчезновения
    }

    [Header("Звук печати")]
    public AudioClip typeSound;           // Короткий звук щелчка (0.05-0.1 сек)
    [Range(0f, 1f)]
    public float typeSoundVolume = 0.3f;  // Громкость звука печати
    [Range(0.8f, 1.2f)]
    public float pitchVariation = 1.05f;  // Вариация высоты тона для естественности

    private AudioSource typeAudioSource;

    [Header("Настройки отображения")]
    public Font thoughtFont;
    public int fontSize = 15;
    public Color textColor = new Color(0.91f, 0.93f, 0.89f, 1f);
    public float maxWidth = 600f;  // Максимальная ширина текста

    private static ThoughtsManager instance;
    private List<Thought> allThoughts = new List<Thought>();
    private HashSet<string> shownThoughts = new HashSet<string>();
    
    private Thought currentThought;
    private string displayedText = "";
    private float typeTimer = 0f;
    private int currentCharIndex = 0;
    private float displayTimer = 0f;
    private float alpha = 0f;
    private bool isTyping = false;
    private bool isDisplaying = false;
    private bool isFadingOut = false;

    private GUIStyle thoughtStyle;
    private bool stylesInitialized = false;

    public static ThoughtsManager Instance
    {
        get
        {
            if (instance == null)
            {
                var obj = new GameObject("ThoughtsManager");
                instance = obj.AddComponent<ThoughtsManager>();
                DontDestroyOnLoad(obj);
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        
        InitializeThoughts();

        // Создаём AudioSource для звука печати
        typeAudioSource = gameObject.AddComponent<AudioSource>();
        typeAudioSource.playOnAwake = false;
        typeAudioSource.spatialBlend = 0f;  // 2D звук
        typeAudioSource.volume = typeSoundVolume;
    }

    // === БАЗА ДАННЫХ МЫСЛЕЙ ===
    private void InitializeThoughts()
    {
        allThoughts.Clear();
        
        // Мысль при прибытии на остров
        allThoughts.Add(new Thought
        {
            id = "arrival_dark",
            text = "Тут так темно...",
            typeSpeed = 0.08f,
            displayTime = 3f,
            fadeInTime = 0.6f,
            fadeOutTime = 1f
        });

        // Мысль после прочтения первой записки
        allThoughts.Add(new Thought
        {
            id = "first_note_david",
            text = "Дэвид... я должен найти его...",
            typeSpeed = 0.06f,
            displayTime = 4f,
            fadeInTime = 0.5f,
            fadeOutTime = 1.2f
        });

        allThoughts.Add(new Thought
        {
            id = "flashlight_with_note",
            text = "Фонарик. Наверное о нем писал Дэвид...",
            typeSpeed = 0.06f,
            displayTime = 4f,
            fadeInTime = 0.5f,
            fadeOutTime = 1f
        });

        allThoughts.Add(new Thought
        {
            id = "flashlight_without_note",
            text = "Фонарик. Может пригодиться.",
            typeSpeed = 0.06f,
            displayTime = 3f,
            fadeInTime = 0.5f,
            fadeOutTime = 1f
        });

        // Сюда можно добавлять новые мысли:
        /*
        allThoughts.Add(new Thought
        {
            id = "some_other_thought",
            text = "Ещё одна мысль...",
            typeSpeed = 0.05f,
            displayTime = 3f
        });
        */
    }

    // === ВЫЗВАТЬ МЫСЛЬ ПО ID ===
    public static void TriggerThought(string thoughtId)
    {
        if (Instance == null) return;
        
        Thought thought = Instance.allThoughts.Find(t => t.id == thoughtId);
        if (thought == null)
        {
            Debug.LogWarning($"Мысль с ID '{thoughtId}' не найдена!");
            return;
        }

        if (Instance.shownThoughts.Contains(thoughtId))
        {
            Debug.Log($"Мысль '{thoughtId}' уже была показана, пропускаем.");
            return;
        }

        Instance.StartThought(thought);
    }

    private void StartThought(Thought thought)
    {
        // Прерываем текущую мысль, если она есть
        StopAllCoroutines();
        
        currentThought = thought;
        displayedText = "";
        currentCharIndex = 0;
        typeTimer = 0f;
        displayTimer = 0f;
        alpha = 0f;
        isTyping = true;
        isDisplaying = false;
        isFadingOut = false;

        StartCoroutine(TypeAndDisplay());
    }

    private IEnumerator TypeAndDisplay()
    {
        // Фаза 1: Печатная машинка
        while (currentCharIndex < currentThought.text.Length)
        {
            typeTimer += Time.unscaledDeltaTime;
            
            if (typeTimer >= currentThought.typeSpeed)
            {
                typeTimer = 0f;
                currentCharIndex++;
                displayedText = currentThought.text.Substring(0, currentCharIndex);
                
                // Проигрываем звук щелчка
                if (typeAudioSource != null && typeSound != null)
                {
                    // Небольшая вариация высоты тона для естественности
                    typeAudioSource.pitch = 1f + Random.Range(-0.05f, 0.05f) * (pitchVariation - 1f);
                    typeAudioSource.PlayOneShot(typeSound, typeSoundVolume);
                }
            }

            // Плавное появление во время печати
            if (alpha < 1f)
            {
                alpha = Mathf.Min(1f, alpha + Time.unscaledDeltaTime / currentThought.fadeInTime);
            }

            yield return null;
        }

        // Фаза 2: Показ полного текста
        isTyping = false;
        isDisplaying = true;
        displayTimer = 0f;

        while (displayTimer < currentThought.displayTime)
        {
            displayTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        // Фаза 3: Плавное исчезновение
        isDisplaying = false;
        isFadingOut = true;
        float fadeTimer = 0f;

        while (fadeTimer < currentThought.fadeOutTime)
        {
            fadeTimer += Time.unscaledDeltaTime;
            alpha = 1f - (fadeTimer / currentThought.fadeOutTime);
            yield return null;
        }

        // Завершение
        alpha = 0f;
        isFadingOut = false;
        currentThought = null;
        displayedText = "";
        
        // Помечаем как показанную
        shownThoughts.Add(currentThought?.id ?? "");
    }

    // === ОТРИСОВКА ===
    private void OnGUI()
    {
        if (string.IsNullOrEmpty(displayedText) || alpha <= 0f)
            return;

        if (!stylesInitialized)
        {
            thoughtStyle = new GUIStyle(GUI.skin.label)
            {
                font = thoughtFont,
                fontSize = fontSize,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = textColor }
            };
            stylesInitialized = true;
        }

        // Сохраняем текущий цвет GUI
        Color previousColor = GUI.color;
        GUI.color = new Color(textColor.r, textColor.g, textColor.b, alpha);

        // Позиция: чуть выше инвентаря (инвентарь на ~87% высоты экрана)
        float screenWidth = Screen.width;
        float screenHeight = Screen.height;
        float yPos = screenHeight * 0.72f; // Чуть выше центра нижней части
        
        Rect textRect = new Rect(
            (screenWidth - maxWidth) / 2f,
            yPos,
            maxWidth,
            60f
        );

        GUI.Label(textRect, displayedText, thoughtStyle);

        // Восстанавливаем цвет
        GUI.color = previousColor;
    }

    // === УТИЛИТЫ ===
    public static bool IsThoughtActive => Instance != null && Instance.isTyping || Instance.isDisplaying || Instance.isFadingOut;
    
    public static void ResetAllThoughts()
    {
        if (Instance != null)
        {
            Instance.shownThoughts.Clear();
            Debug.Log("Все мысли сброшены.");
        }
    }
}