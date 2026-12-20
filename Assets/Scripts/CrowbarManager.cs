using UnityEngine;

public class CrowbarManager : MonoBehaviour
{
    [Header("Настройки предмета")]
    public string itemName = "Лом";
    public Transform crowbarModel; // CrowbarHolder

    [Header("Управление")]
    public KeyCode equipKey = KeyCode.J;

    [Header("Звук")]
    public AudioClip equipSound;   // Один звук на взятие и убирание
    [Range(0f, 1f)] public float equipVolume = 0.7f;
    private AudioSource toolAudio;

    [Header("Поза напряжения (выдергивание)")]
    public Vector3 strainOffset = new Vector3(0.15f, -0.1f, 0.25f);
    public Vector3 strainRotation = new Vector3(-20f, 0f, 10f);

    [Header("Плавность")]
    public float strainSpeed = 8f;
    public float returnSpeed = 12f;

    public bool IsEquipped { get; private set; } = false;

    private Vector3 originalLocalPos;
    private Quaternion originalLocalRot;
    private bool isStraining = false;

    void Start()
    {
        if (crowbarModel != null)
        {
            originalLocalPos = crowbarModel.localPosition;
            originalLocalRot = crowbarModel.localRotation;
            crowbarModel.gameObject.SetActive(false);
        }

        // Отдельный AudioSource, чтобы не конфликтовать с шагами (там меняется pitch)
        GameObject audioObj = new GameObject("CrowbarAudio");
        audioObj.transform.SetParent(transform, false);
        toolAudio = audioObj.AddComponent<AudioSource>();
        toolAudio.playOnAwake = false;
        toolAudio.spatialBlend = 0f; // 2D — звук действия самого игрока
        toolAudio.pitch = 1f;
    }

    void Update()
    {
        bool hasItem = Inventory.Instance != null && Inventory.Instance.HasItem(itemName);

        if (hasItem && !InventoryUI.IsModal && Input.GetKeyDown(equipKey))
        {
            ToggleEquip();
        }

        if (!IsEquipped || crowbarModel == null) return;

        Vector3 targetPos = isStraining ? originalLocalPos + strainOffset : originalLocalPos;
        Quaternion targetRot = isStraining ? originalLocalRot * Quaternion.Euler(strainRotation) : originalLocalRot;

        float currentSpeed = isStraining ? strainSpeed : returnSpeed;

        crowbarModel.localPosition = Vector3.Lerp(crowbarModel.localPosition, targetPos, Time.deltaTime * currentSpeed);
        crowbarModel.localRotation = Quaternion.Slerp(crowbarModel.localRotation, targetRot, Time.deltaTime * currentSpeed);
    }

    public void Stow()
    {
        if (IsEquipped) ToggleEquip();
    }

    private void ToggleEquip()
    {
        if (!IsEquipped) GetComponent<HammerManager>()?.Stow();
        IsEquipped = !IsEquipped;

        if (crowbarModel != null)
        {
            crowbarModel.gameObject.SetActive(IsEquipped);
        }

        // Единый звук на взятие и убирание
        if (toolAudio != null && equipSound != null)
        {
            toolAudio.PlayOneShot(equipSound, equipVolume);
        }

        if (!IsEquipped)
        {
            isStraining = false;
        }
    }

    public void StartPrying()
    {
        isStraining = true;
    }

    public void StopPrying()
    {
        isStraining = false;
    }
}
