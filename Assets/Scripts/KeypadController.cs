using UnityEngine;
using TMPro;

public class KeypadController : MonoBehaviour
{
    public static bool IsPanelOpen = false; // <-- ЭТА СТРОКА ВАЖНА

    [Header("Код")]
    public int[] correctCode = new int[] { 3, 7, 1 };

    [Header("UI")]
    public GameObject codePanel;
    public TMP_InputField[] inputFields;

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip successSound;
    public AudioClip errorSound;

    private CrateLid linkedLid;

    void Start()
    {
        linkedLid = GetComponentInParent<CrateLid>();

        if (codePanel != null) codePanel.SetActive(false);

        foreach (var field in inputFields)
        {
            if (field != null) field.contentType = TMP_InputField.ContentType.IntegerNumber;
        }
    }

    public void OpenKeypad()
    {
        if (linkedLid != null && linkedLid.isUnlocked) return;

        if (codePanel != null)
        {
            IsPanelOpen = true; // <-- ДОБАВЬ ЭТО
            codePanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            foreach (var field in inputFields) if (field != null) field.text = "";
            if (inputFields.Length > 0 && inputFields[0] != null) inputFields[0].Select();

            PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
            if (movement != null) movement.enabled = false;
        }
    }

    public void CheckCode()
    {
        Debug.Log("Кнопка нажата! Проверяем код...");

        if (inputFields == null || inputFields.Length < 3)
        {
            Debug.LogError("Поля ввода не назначены в инспекторе!");
            return;
        }

        int[] enteredCode = new int[3];
        for (int i = 0; i < 3; i++)
        {
            string fieldText = inputFields[i].text;
            Debug.Log($"Поле {i + 1}: '{fieldText}'");

            if (!int.TryParse(fieldText, out enteredCode[i]))
            {
                Debug.LogError($"Не удалось преобразовать '{fieldText}' в число!");
                PlayError();
                return;
            }
        }

        Debug.Log($"Введенный код: {enteredCode[0]}-{enteredCode[1]}-{enteredCode[2]}");
        Debug.Log($"Правильный код: {correctCode[0]}-{correctCode[1]}-{correctCode[2]}");

        if (System.Linq.Enumerable.SequenceEqual(enteredCode, correctCode))
        {
            Debug.Log("КОД ВЕРНЫЙ! Открываем ящик...");
            UnlockCrate();
        }
        else
        {
            Debug.Log("КОД НЕВЕРНЫЙ!");
            PlayError();
        }
    }

    void UnlockCrate()
    {
        Debug.Log("=== UnlockCrate вызван! ===");

        if (linkedLid != null)
        {
            Debug.Log($"linkedLid найден: {linkedLid.name}");
            Debug.Log($"Текущее состояние isUnlocked: {linkedLid.isUnlocked}");

            linkedLid.UnlockAndOpen();

            Debug.Log($"После вызова isUnlocked: {linkedLid.isUnlocked}");
        }
        else
        {
            Debug.LogError("ОШИБКА: linkedLid НЕ НАЙДЕН! Проверьте иерархию объектов.");
            Debug.LogError("Замок должен быть дочерним объектом Крышки или Ящика.");
        }

        if (audioSource != null && successSound != null)
            audioSource.PlayOneShot(successSound);
        else
            Debug.LogWarning("AudioSource или successSound не назначены!");

        CloseKeypad();
    }

    void PlayError()
    {
        if (audioSource != null && errorSound != null) audioSource.PlayOneShot(errorSound);
        foreach (var field in inputFields) if (field != null) field.text = "";
        if (inputFields.Length > 0 && inputFields[0] != null) inputFields[0].Select();
    }

    public void CloseKeypad()
    {
        IsPanelOpen = false; // <-- ДОБАВЬ ЭТО

        if (codePanel != null) codePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        if (movement != null) movement.enabled = true;
    }

    public void OnConfirmButton() => CheckCode();
    public void OnCloseButton() => CloseKeypad();
}