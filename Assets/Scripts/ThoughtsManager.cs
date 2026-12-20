using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-200)]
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
        public bool isRepeatable = false; 
    }

    [Header("Звук печати")]
    public AudioClip typeSound;           // Короткий звук щелчка (0.05-0.1 сек)
    [Range(0f, 1f)]
    public float typeSoundVolume = .008f;  // Громкость звука печати
    [Range(0.8f, 1.2f)]
    public float pitchVariation = 1.05f;  // Вариация высоты тона для естественности

    private AudioSource typeAudioSource;
    [SerializeField] AudioClip[] thoughtVoices;
    [SerializeField, Range(0,1)] float voiceVolume = 1f;
    private AudioSource voice;
    private readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();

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
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
        voice.priority = 32;
        if (thoughtVoices != null)
            foreach (var clip in thoughtVoices)
                if (clip) clips[clip.name] = clip;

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
            text = "Дэвид... Я должен найти его... Но сперва нужно починить свет...",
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

                // Мысли при подборе изоленты
        allThoughts.Add(new Thought
        {
            id = "tape_first",
            text = "Изолента. Может быть полезной...",
            typeSpeed = 0.06f,
            displayTime = 3f,
            fadeInTime = 0.5f,
            fadeOutTime = 1f
        });

        allThoughts.Add(new Thought
        {
            id = "tape_duplicate",
            text = "Ещё одна изолента...",
            typeSpeed = 0.06f,
            displayTime = 2.5f,
            fadeInTime = 0.5f,
            fadeOutTime = 1f
        });

        // Мысли при подборе отвёртки
        allThoughts.Add(new Thought
        {
            id = "screwdriver_first",
            text = "Отвёртка. Без неё никуда...",
            typeSpeed = 0.06f,
            displayTime = 3f,
            fadeInTime = 0.5f,
            fadeOutTime = 1f
        });

        allThoughts.Add(new Thought
        {
            id = "screwdriver_duplicate",
            text = "Ещё одна отвёртка. Зачем мне две?",
            typeSpeed = 0.06f,
            displayTime = 3f,
            fadeInTime = 0.5f,
            fadeOutTime = 1f
        });


                // === ЛОМ ===
        allThoughts.Add(new Thought { id = "crowbar_known", text = "Видимо, тот самый лом...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "crowbar_unknown", text = "Хм. Лом. Что он делает под кроватью...", typeSpeed = 0.06f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f });

        // === ЗАПИСКИ С ЦИФРАМИ (3 шт) ===
        allThoughts.Add(new Thought { id = "number_note_1", text = "Цифра...", typeSpeed = 0.08f, displayTime = 2f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "number_note_2", text = "Еще одна цифра...", typeSpeed = 0.08f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "number_note_3", text = "Последняя цифра. Теперь я могу подобрать код...", typeSpeed = 0.08f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });

        // === ДЕТАЛЬ ГЕНЕРАТОРА ===
        allThoughts.Add(new Thought { id = "part_known", text = "Видимо, это та самая деталь...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "part_unknown", text = "Судя по всему какая-то деталь...", typeSpeed = 0.06f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });

        // === ПРОВОДА (3 шт) ===
        allThoughts.Add(new Thought { id = "wires_1", text = "Провода...", typeSpeed = 0.06f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "wires_2", text = "Еще одни провода...", typeSpeed = 0.06f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "wires_3", text = "Наконец-то. Последние провода...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });

        // === КЛЮЧИ ===
        allThoughts.Add(new Thought { id = "key_house", text = "По-видимому, ключ от дома...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "key_garage_known", text = "Тот самый ключ от гаража...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "key_garage_unknown", text = "Хм. Ключ...", typeSpeed = 0.06f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "key_lighthouse_known", text = "Тот самый ключ от люка...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "key_lighthouse_unknown", text = "Хм. Какой-то ключ...", typeSpeed = 0.06f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });

        // === ДЕТСКИЙ РИСУНОК ===
        allThoughts.Add(new Thought { id = "child_drawing", text = "Этот рисунок - возможно, последнее, что от него осталось...", typeSpeed = 0.06f, displayTime = 4f, fadeInTime = 0.5f, fadeOutTime = 1.2f });

        // === СЮЖЕТНЫЕ ЗАПИСКИ  ===
        allThoughts.Add(new Thought { id = "note_box", text = "Хм. Три цифры...", typeSpeed = 0.07f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_dresser", text = "Нужно починить генератор...", typeSpeed = 0.07f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_stove", text = "Никогда не слышал эту легенду.", typeSpeed = 0.07f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_chair", text = "Просто используй свет. Что это значит...", typeSpeed = 0.07f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_hatch", text = "Подсказки...", typeSpeed = 0.08f, displayTime = 2f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_remote", text = "Свет требует жертвы?...", typeSpeed = 0.07f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_bed", text = "Что может знать паук?...", typeSpeed = 0.08f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_fridge", text = "Этот рисунок он нарисовал в 5 лет...", typeSpeed = 0.07f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "note_flamingo", text = "Что за чертово место...", typeSpeed = 0.07f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f });

        // === НЕСЮЖЕТНЫЕ ЗАПИСКИ ===
        allThoughts.Add(new Thought { 
            id = "note_table", 
            text = "В этом месте можно сойти с ума...", 
            typeSpeed = 0.06f, displayTime = 4.5f, fadeInTime = 0.5f, fadeOutTime = 1.2f 
        });
        allThoughts.Add(new Thought { 
            id = "note_floor2", 
            text = "Тишина громче крика?...", 
            typeSpeed = 0.06f, displayTime = 4.5f, fadeInTime = 0.5f, fadeOutTime = 1.2f 
        });
        allThoughts.Add(new Thought { 
            id = "note_garage", 
            text = "Принять тьму...", 
            typeSpeed = 0.06f, displayTime = 5f, fadeInTime = 0.5f, fadeOutTime = 1.2f 
        });
        allThoughts.Add(new Thought { 
            id = "note_floor3", 
            text = "Только тишина... и только темнота...", 
            typeSpeed = 0.06f, displayTime = 4.5f, fadeInTime = 0.5f, fadeOutTime = 1.2f 
        });
        allThoughts.Add(new Thought { 
            id = "note_pier", 
            text = "Почему он все еще мигает?...", 
            typeSpeed = 0.06f, displayTime = 5f, fadeInTime = 0.5f, fadeOutTime = 1.2f 
        });

        // === ПРЕДУПРЕЖДЕНИЯ В ВОДЕ ===
        allThoughts.Add(new Thought { 
            id = "water_warn_1", 
            text = "Какая холодная вода...", 
            typeSpeed = 0.08f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f,
            isRepeatable = true
        });
        allThoughts.Add(new Thought { 
            id = "water_warn_2", 
            text = "Эта вода слишком холодная...", 
            typeSpeed = 0.08f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f,
            isRepeatable = true 
        });
        allThoughts.Add(new Thought { 
            id = "water_warn_3", 
            text = "Не стоит заходить так далеко...", 
            typeSpeed = 0.08f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f,
            isRepeatable = true 
        });
        allThoughts.Add(new Thought { 
            id = "water_warn_4", 
            text = "Течение становится сильнее. Нужно вернуться.", 
            typeSpeed = 0.08f, displayTime = 4f, fadeInTime = 0.5f, fadeOutTime = 1f,
            isRepeatable = true 
        });
        allThoughts.Add(new Thought { 
            id = "water_warn_5", 
            text = "Здесь слишком глубоко. Я не должен быть здесь.", 
            typeSpeed = 0.08f, displayTime = 4f, fadeInTime = 0.5f, fadeOutTime = 1f,
            isRepeatable = true 
        });

        // === ДВЕРИ (вызываются с задержкой из DoorController) ===
        allThoughts.Add(new Thought { id = "door_house", text = "Здесь кто-нибудь есть?", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "door_generator", text = "Вот и генератор...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "door_toilet", text = "Здесь тоже никого...", typeSpeed = 0.06f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "door_lighthouse", text = "Вот и лампа. Я добрался до нее...", typeSpeed = 0.06f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f });

        allThoughts.Add(new Thought { 
            id = "door_lighthouse_locked", 
            text = "Эта дверь тоже закрыта... Ключ не помогает...", 
            typeSpeed = 0.07f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f 
        });

        // === ГЕНЕРАТОР ===
        allThoughts.Add(new Thought { id = "generator_success", text = "Генератор работает. Теперь нужно зажечь лампу маяка...", typeSpeed = 0.06f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f });
        allThoughts.Add(new Thought { id = "generator_fail_1", text = "Не заводиться...", typeSpeed = 0.07f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f, isRepeatable = true });
        allThoughts.Add(new Thought { id = "generator_fail_2", text = "Я что-то пропустил...", typeSpeed = 0.07f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f, isRepeatable = true });
        allThoughts.Add(new Thought { id = "generator_fail_3", text = "Хм. Не работает...", typeSpeed = 0.07f, displayTime = 2.5f, fadeInTime = 0.5f, fadeOutTime = 1f, isRepeatable = true });

        // === МАЯК ===
        allThoughts.Add(new Thought { id = "lighthouse_lit", text = "Свет починил. Теперь можно тщательнее осмотреть остров...", typeSpeed = 0.06f, displayTime = 3.5f, fadeInTime = 0.5f, fadeOutTime = 1f });

        // === ЯЩИК С КОДОМ ===
        allThoughts.Add(new Thought { id = "crate_opened", text = "371... Подошел...", typeSpeed = 0.07f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f });

        allThoughts.Add(new Thought { 
            id = "return_to_lamp", text = "Нужно вернуться к лампе...",
            typeSpeed = .05f, displayTime = 3f
        });
        allThoughts.Add(new Thought {
            id = "door_locked_narrative",
            text = "Черт. Почему дверь закрыта...", 
            typeSpeed = 0.07f, displayTime = 3f, fadeInTime = 0.5f, fadeOutTime = 1f 
        });


        allThoughts.Add(new Thought { 
            id = "stove_thought", 
            text = "Нужен хоть какой-то свет. Можно разжечь печь...", 
            typeSpeed = 0.07f, displayTime = 4f, fadeInTime = 0.5f, fadeOutTime = 1f 
        });
        allThoughts.Add(new Thought {
            id = "fire_relief", text = "Черт... Что это было...",
            typeSpeed = .05f, displayTime = 2f, fadeOutTime = .65f
        });
        allThoughts.Add(new Thought {
            id = "fire_lamp", text = "Теперь нужно пройти к лампе...",
            typeSpeed = .03f, displayTime = 1.15f, fadeOutTime = .35f
        });
        allThoughts.Add(new Thought {
            id = "fire_hammer", text = "Нужно что то вроде тяжелого молота...",
            typeSpeed = .05f, displayTime = 3f
        });
        allThoughts.Add(new Thought {
            id = "exit_house", text = "Нужно открыть входную дверь..."
        });
        allThoughts.Add(new Thought {
            id = "need_picks", text = "Молот тут не поможет... Нужны отмычки..."
        });
        allThoughts.Add(new Thought {
            id = "david_found", text = "Дэвид...", typeSpeed = .14f, displayTime = 2.2f
        });
        allThoughts.Add(new Thought {
            id = "last_watch", text = "Я сменил тебя на посту, сынок.", typeSpeed = .065f, displayTime = 2.5f
        });
        allThoughts.Add(new Thought {
            id = "find_david", text = "Нужно найти Дэвида..."
        });
        allThoughts.Add(new Thought {
            id = "drive_levers", text = "Теперь рычаги...", isRepeatable = true
        });
        allThoughts.Add(new Thought {
            id = "drive_won", text = "Свет держится... Я остановил её."
        });
        allThoughts.Add(new Thought {
            id = "manual_drive", text = "Придется запускать ручным приводом...",
            typeSpeed = .032f, displayTime = 1.4f
        });
        allThoughts.Add(new Thought {
            id = "lamp_restart", text = "Теперь надо включить лампу...",
            typeSpeed = .05f, displayTime = 3f
        });
        allThoughts.Add(new Thought {
            id = "hammer_found", text = "Можно попробовать выбить дверь к лампе...",
            typeSpeed = .05f, displayTime = 3f
        });
    }

    public static bool IsShowing(string id) => Instance.currentThought?.id == id;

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

        // === ИЗМЕНЕННАЯ СТРОКА: пропускаем проверку, если мысль можно повторять ===
        if (!thought.isRepeatable && Instance.shownThoughts.Contains(thoughtId))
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
        voice.Stop();
        if (clips.TryGetValue(thought.id, out var clip))
        {
            voice.clip = clip;
            voice.volume = voiceVolume;
            voice.Play();
        }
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
                    typeAudioSource.PlayOneShot(typeSound);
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

        while (displayTimer < currentThought.displayTime || voice.isPlaying)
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
            Instance.StopAllCoroutines();
            Instance.voice.Stop();
            Instance.typeAudioSource.Stop();
            Instance.currentThought = null;
            Instance.displayedText = "";
            Instance.isTyping = Instance.isDisplaying = Instance.isFadingOut = false;
            Instance.shownThoughts.Clear();
            Debug.Log("Все мысли сброшены.");
        }
    }
}
