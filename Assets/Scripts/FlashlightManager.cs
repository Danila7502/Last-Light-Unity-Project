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

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip clickSound; // Звук щелчка (один для вкл и выкл)

    public bool isTurnedOn = false; // Меняем private на public

    void Start()
    {
        // Гарантируем, что audioSource назначен
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        
        // Настраиваем звук как 2D (чтобы щелчок был слышен четко, как интерфейс/действие игрока)
        audioSource.spatialBlend = 0f; 

        // Изначально выключаем фонарик при старте игры
        SetFlashlightState(false);
    }

    void Update()
    {
        // Проверяем, есть ли фонарик в инвентаре
        if (Inventory.Instance != null && Inventory.Instance.HasItem(itemName))
        {
            // Реагируем на клавишу L только если не открыто меню/инвентарь
            if (!InventoryUI.IsModal && Input.GetKeyDown(KeyCode.L))
            {
                ToggleFlashlight();
            }
        }
        else
        {
            // Если фонарик забрали/выкинули, а он был включен — выключаем его
            if (isTurnedOn)
            {
                SetFlashlightState(false);
            }
        }
    }

    private void ToggleFlashlight()
    {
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
}