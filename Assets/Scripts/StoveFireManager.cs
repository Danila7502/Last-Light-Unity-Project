using UnityEngine;
using System.Collections.Generic;

public class StoveFireManager : MonoBehaviour
{
    public static bool isSequenceActive = false;

    [Header("Предметы (ScriptableObject)")]
    public Item matchesItem;
    public Item kindlingItem;
    public Item planksItem;

    [Header("Визуал в печи")]
    [Tooltip("3D-модель дров, которая появится внутри (изначально скрыта)")]
    public GameObject planksModelInStove;
    
    [Tooltip("Эффект огня: GameObject с Light + Particle System (или VideoPlayer). Изначально скрыт")]
    public GameObject fireEffectInStove;

    [Header("Дверцы печи")]
    public StoveDoors stoveDoors;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioClip placeWoodSound;
    public AudioClip matchStrikeLoopSound;
    public AudioClip fireIgnitionSound;
    public AudioClip fireCrackleLoop;
    [Range(0, 1)] public float crackleVolume = .4f;

    [Header("Механика розжига")]
    [Tooltip("Сколько секунд нужно удерживать E")]
    public float holdTime = 3f;

    // Ссылки для интеграции с PlayerInteraction
    private bool planksPlaced = false;
    private bool isLighting = false;
    private float holdTimer = 0f;

    // Ссылки на интерактивные объекты предметов, чтобы включить их только после блэкаута
    [Header("Ссылки на предметы на сцене (для активации)")]
    public Interactable matchesInteractable;
    public Interactable kindlingInteractable;
    public Interactable planksInteractable;

    public static void ActivateSequence()
    {
        isSequenceActive = true;
        Debug.Log("Последовательность с печью активирована!");
    }

    void Start()
    {
        isSequenceActive = false;
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 10f;

        // Изначально скрываем визуальные элементы
        if (planksModelInStove != null) planksModelInStove.SetActive(false);
        if (fireEffectInStove != null) fireEffectInStove.SetActive(false);

        // Отключаем предметы на сцене до блэкаута
        if (matchesInteractable != null) matchesInteractable.enabled = false;
        if (kindlingInteractable != null) kindlingInteractable.enabled = false;
        if (planksInteractable != null) planksInteractable.enabled = false;
    }

    public string GetPrompt()
    {
        if (!isSequenceActive) return "";

        // Отображаем прогресс розжига
        if (isLighting)
        {
            return "Разжигаем огонь…";
        }

        List<string> missing = new List<string>();
        
        // Если доски ещё не положены, проверяем их наличие
        if (!planksPlaced && !HasItem(planksItem)) 
            missing.Add("доски");
        
        if (!HasItem(kindlingItem)) missing.Add("розжиг");
        if (!HasItem(matchesItem)) missing.Add("спички");

        if (missing.Count > 0)
        {
            return "Нужно: " + string.Join(", ", missing);
        }

        if (!planksPlaced)
        {
            return "Нажмите E — положить доски";
        }

        return "Удерживайте E — разжечь огонь";
    }

    public void OnInteract()
    {
        Debug.Log("StoveFireManager.OnInteract вызван! planksPlaced = " + planksPlaced);
        if (!isSequenceActive) return;

        if (!planksPlaced)
        {
            // Проверяем наличие досок в инвентаре
            if (!HasItem(planksItem))
            {
                Debug.Log("Доски не найдены в инвентаре!");
                return;
            }

            Debug.Log("Пытаемся удалить доски. Есть ли они в инвентаре? " + HasItem(planksItem));
            Inventory.Instance.RemoveItems(planksItem, 1);
            Debug.Log("Доски удалены. planksModelInStove активен? " + (planksModelInStove != null ? planksModelInStove.activeSelf : "null"));
            
            if (planksModelInStove != null) planksModelInStove.SetActive(true);
            if (placeWoodSound != null) audioSource.PlayOneShot(placeWoodSound);
            planksPlaced = true;
            Debug.Log("planksPlaced установлен в true!");
        }
        else
        {
            // Проверяем наличие всех предметов перед розжигом
            if (!HasItem(matchesItem) || !HasItem(kindlingItem))
            {
                Debug.Log("Не хватает спичек или розжига для начала розжига!");
                return;
            }

            // Начинаем розжиг
            StartLightingProcess();
        }
    }

    public void StartLightingProcess()
    {
        Debug.Log("StartLightingProcess вызван! isLighting = " + isLighting);
        if (isLighting) return;
        isLighting = true;
        holdTimer = 0f;
        if (matchStrikeLoopSound != null)
        {
            audioSource.loop = true;
            audioSource.clip = matchStrikeLoopSound;
            audioSource.Play();
        }
    }

    public void UpdateLighting(float deltaTime)
    {
        if (!isLighting) return;

        holdTimer += deltaTime;

        if (holdTimer >= holdTime)
        {
            FinishLighting();
        }
    }

    public void CancelLighting()
    {
        if (isLighting)
        {
            isLighting = false;
            holdTimer = 0f;
            audioSource.Stop();
            audioSource.loop = false;
        }
    }

    public float GetLightingProgress()
    {
        return isLighting ? Mathf.Clamp01(holdTimer / holdTime) : 0f;
    }

    public bool IsLighting()
    {
        return isLighting;
    }

    private void FinishLighting()
    {
        isLighting = false;
        audioSource.Stop();
        audioSource.loop = false;

        // Удаляем спички и розжиг из инвентаря
        Inventory.Instance.RemoveItems(matchesItem, 1);
        Inventory.Instance.RemoveItems(kindlingItem, 1);

        // Включаем огонь
        if (fireEffectInStove != null) fireEffectInStove.SetActive(true);
        FindFirstObjectByType<WindowHaunting>()?.OnFireLit();
        FindFirstObjectByType<HammerManager>()?.OnFireLit();
        StartCoroutine(ThoughtsAfterFire());
        if (fireIgnitionSound != null) audioSource.PlayOneShot(fireIgnitionSound);
        if (fireCrackleLoop)
        {
            var crackle = gameObject.AddComponent<AudioSource>();
            crackle.clip = fireCrackleLoop;
            crackle.loop = true;
            crackle.spatialBlend = 1;
            crackle.minDistance = 1.3f;
            crackle.maxDistance = 9;
            crackle.rolloffMode = AudioRolloffMode.Linear;
            crackle.volume = crackleVolume;
            crackle.Play();
        }

        // Закрываем и блокируем нижнюю дверцу навсегда
        if (stoveDoors != null)
        {
            stoveDoors.LockLowerDoorPermanently();
        }

        Debug.Log("Огонь разведен!");
    }

    private System.Collections.IEnumerator ThoughtsAfterFire()
    {
        ThoughtsManager.TriggerThought("fire_relief");
        yield return new WaitForSecondsRealtime(4.5f);
        while (ThoughtsManager.IsShowing("fire_relief")) yield return null;
        ThoughtsManager.TriggerThought("fire_lamp");
        yield return new WaitForSecondsRealtime(2.5f);
        while (ThoughtsManager.IsShowing("fire_lamp")) yield return null;
        ThoughtsManager.TriggerThought("fire_hammer");
        FindFirstObjectByType<HammerManager>()?.Reveal();
    }

    private bool HasItem(Item item)
    {
        return Inventory.Instance != null && Inventory.Instance.HasItem(item.itemName);
    }

    public void EnablePickupItems()
    {
        if (matchesInteractable != null) matchesInteractable.enabled = true;
        if (kindlingInteractable != null) kindlingInteractable.enabled = true;
        if (planksInteractable != null) planksInteractable.enabled = true;
    }
}
