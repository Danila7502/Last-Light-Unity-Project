using UnityEngine;

public class FlashlightManager : MonoBehaviour
{
    [Header("Настройки")]
    public string itemName = "Фонарик"; // Должно совпадать с именем в ScriptableObject

    [Header("Объекты в руке игрока")]
    public GameObject flashlightModelInHand; // Модель фонарика в руке
    public Light flashlightBeam;             // Источник света (Spot Light)

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip clickSound;

    private bool isTurnedOn = false;

    // --- ДОБАВЛЕННЫЙ МЕТОД ---
    void Start()
    {
        // Гарантированно выключаем фонарик при старте игры, 
        // даже если в редакторе стоит галочка активности
        SetFlashlightState(false);
    }
    // -------------------------

    void Update()
    {
        // Проверяем, есть ли фонарик в инвентаре
        if (Inventory.Instance != null && Inventory.Instance.HasItem(itemName))
        {
            // Реагируем на нажатие L только если меню не открыто
            if (!InventoryUI.IsModal && Input.GetKeyDown(KeyCode.L))
            {
                ToggleFlashlight();
            }
        }
        else
        {
            // Если фонарика нет в инвентаре (например, мы его еще не подобрали), 
            // он должен быть гарантированно выключен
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

    // Публичный метод на случай, если нужно принудительно выключить фонарик из другого скрипта
    public void ForceTurnOff()
    {
        isTurnedOn = false;
        SetFlashlightState(false);
    }
}