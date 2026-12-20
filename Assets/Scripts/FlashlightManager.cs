using UnityEngine;

// Эта строка гарантирует, что у объекта всегда будет AudioSource
[RequireComponent(typeof(AudioSource))]
public class FlashlightManager : MonoBehaviour
{
    [Header("Предмет")]
    public string itemName = "Фонарик"; // Имя предмета из инвентаря

    [Header("Модель и свет")]
    public GameObject flashlightModelInHand; // Модель фонарика в руке
    public Light flashlightBeam;             // Источник света (Spot Light)

    [Header("Поломка после блэкаута")]
    [Tooltip("Сломан ли фонарик (мерцает и почти не светит)")]
    public bool isBroken = false;
    
    [Tooltip("Минимальная яркость сломанного фонарика")]
    public float brokenMinIntensity = 0.05f;
    
    [Tooltip("Максимальная яркость сломанного фонарика")]
    public float brokenMaxIntensity = 0.3f;
    
    [Tooltip("Скорость мерцания сломанного фонарика")]
    public float flickerSpeed = 12f;
    
    private float baseIntensity = 1f;
    private float flickerTime = 0f;

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip clickSound; // Звук щелчка (один для вкл и выкл)

    public bool isTurnedOn = false; // Меняем private на public

    void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        audioSource.spatialBlend = 0f; 

        if (flashlightBeam != null)
        {
            baseIntensity = flashlightBeam.intensity;
        }

        SetFlashlightState(false);
    }

    void Update()
    {
        if (Inventory.Instance != null && Inventory.Instance.HasItem(itemName))
        {
            if (!InventoryUI.IsModal && Input.GetKeyDown(KeyCode.L))
            {
                ToggleFlashlight();
            }
        }
        else
        {
            if (isTurnedOn)
            {
                SetFlashlightState(false);
            }
        }

        // === ЛОГИКА МЕРЦАНИЯ СЛОМАННОГО ФОНАРИКА ===
        if (isTurnedOn && isBroken && flashlightBeam != null)
        {
            flickerTime += Time.deltaTime * flickerSpeed;
            float noise = Mathf.PerlinNoise(flickerTime, 0f);
            
            // 8% шанс каждый кадр, что фонарик полностью "моргнет" (выключится на долю секунды)
            if (Random.value < 0.08f)
            {
                flashlightBeam.intensity = 0f;
                if (flashlightModelInHand != null) flashlightModelInHand.SetActive(false);
            }
            else
            {
                // Иначе светит тускло и неровно
                float currentIntensity = Mathf.Lerp(brokenMinIntensity, brokenMaxIntensity, noise);
                flashlightBeam.intensity = currentIntensity;
                if (flashlightModelInHand != null) flashlightModelInHand.SetActive(true);
            }
        }
        else if (isTurnedOn && !isBroken && flashlightBeam != null)
        {
            // Если фонарик вдруг починили (на всякий случай), возвращаем нормальную яркость
            flashlightBeam.intensity = baseIntensity;
            if (flashlightModelInHand != null) flashlightModelInHand.SetActive(true);
        }
    }

    private void ToggleFlashlight()
    {
        if (!isTurnedOn) GetComponent<HammerManager>()?.Stow();
        isTurnedOn = !isTurnedOn;
        SetFlashlightState(isTurnedOn);

        // Проигрываем звук щелчка
        if (audioSource != null && clickSound != null)
        {
            audioSource.PlayOneShot(clickSound);
        }
    }

    private void SetFlashlightState(bool state)
    {
        if (flashlightModelInHand != null)
        {
            flashlightModelInHand.SetActive(state);
        }

        if (flashlightBeam != null)
        {
            flashlightBeam.enabled = state;
        }
    }

    // Принудительное выключение (например, при утоплении), звук при этом НЕ играем
    public void ForceTurnOff()
    {
        isTurnedOn = false;
        SetFlashlightState(false);
    }

    /// <summary>
    /// Переводит фонарик в режим мерцания и слабого света
    /// </summary>
    public void SetBroken(bool broken)
    {
        isBroken = broken;
    }
}
