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
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 10f;

        // Изначально скрываем визуальные элементы
        if (planksModelInStove != null) planksModelInStove.SetActive(false);
        if (fireEffectInStove != null) fireEffectInStove.SetActive(false);
    }

    void Update()
    {
        if (!isSequenceActive || !planksPlaced || isLighting) return;

        // Логика удержания кнопки (вызывается из PlayerInteraction)
        // Этот метод вызывается externally, но таймер ведем здесь
    }

    public string GetPrompt()
    {
        if (!isSequenceActive) return ""; // До блэкаута подсказки нет

        List<string> missing = new List<string>();
        if (!HasItem(planksItem)) missing.Add("доски");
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
        if (!isSequenceActive) return;

        if (!planksPlaced)
        {
            // ШАГ 1: Кладем дрова
            Inventory.Instance.RemoveItems(planksItem, 1);
            if (planksModelInStove != null) planksModelInStove.SetActive(true);
            if (placeWoodSound != null) audioSource.PlayOneShot(placeWoodSound);
            
            planksPlaced = true;
        }
        else
        {
            // ШАГ 2: Начинаем розжиг (управляется через PlayerInteraction для прогресс-бара)
            StartLightingProcess();
        }
    }

    public void StartLightingProcess()
    {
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
        if (fireIgnitionSound != null) audioSource.PlayOneShot(fireIgnitionSound);

        // Закрываем и блокируем нижнюю дверцу навсегда
        if (stoveDoors != null)
        {
            stoveDoors.LockLowerDoorPermanently();
        }

        Debug.Log("Огонь разведен!");
    }

    private bool HasItem(Item item)
    {
        return Inventory.Instance != null && Inventory.Instance.HasItem(item.itemName);
    }

    // Метод, который активирует предметы на сцене, когда приходит время
    public void EnablePickupItems()
    {
        if (matchesInteractable != null) matchesInteractable.enabled = true;
        if (kindlingInteractable != null) kindlingInteractable.enabled = true;
        if (planksInteractable != null) planksInteractable.enabled = true;
    }
}