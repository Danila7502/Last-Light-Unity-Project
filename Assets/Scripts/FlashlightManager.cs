using UnityEngine;

public class FlashlightManager : MonoBehaviour
{
    [Header("Настройки")]
    public string itemName = "Фонарик"; // Должно совпадать с именем в ScriptableObject

    [Header("Объекты в руке игрока")]
    public GameObject flashlightModelInHand; // Модель фонарика, прикрепленная к камере/руке
    public Light flashlightBeam;             // Источник света (Spot Light)

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip clickSound;

    private bool isTurnedOn = false;

    void Update()
    {
        // Проверяем, есть ли фонарик в инвентаре
        if (Inventory.Instance != null && Inventory.Instance.HasItem(itemName))
        {
            // Реагируем на нажатие L только если инвентарь/меню не открыты
            if (!InventoryUI.IsModal && Input.GetKeyDown(KeyCode.L))
            {
                ToggleFlashlight();
            }
        }
        else
        {
            // Если фонарик выкинули или потеряли (гипотетически), выключаем его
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

    // Публичный метод, чтобы другие скрипты могли принудительно выключить фонарик (например, при смерти)
    public void ForceTurnOff()
    {
        isTurnedOn = false;
        SetFlashlightState(false);
    }
}