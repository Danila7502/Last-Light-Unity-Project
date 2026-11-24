using UnityEngine;
using TMPro;

public class KeypadController : MonoBehaviour
{
    public static bool IsPanelOpen = false; // Важно для InteractionPrompt

    [Header("Код")]
    public int[] correctCode = new int[] { 3, 7, 1 };

    [Header("UI")]
    public GameObject codePanel;
    public TMP_InputField[] inputFields;

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip successSound;
    public AudioClip errorSound;

    [Header("Крышка")]
    public CrateLid linkedLid; // Прямая ссылка, чтобы не зависеть от иерархии

    void Start()
    {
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
            IsPanelOpen = true;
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
        if (inputFields == null || inputFields.Length < 3) return;

        int[] enteredCode = new int[3];
        for (int i = 0; i < 3; i++)
        {
            if (!int.TryParse(inputFields[i].text, out enteredCode[i]))
            {
                PlayError();
                return;
            }
        }

        if (System.Linq.Enumerable.SequenceEqual(enteredCode, correctCode))
        {
            UnlockCrate();
        }
        else
        {
            PlayError();
        }
    }

    void UnlockCrate()
    {
        if (linkedLid != null) linkedLid.UnlockAndOpen();
        if (audioSource != null && successSound != null) audioSource.PlayOneShot(successSound);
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
        IsPanelOpen = false;
        if (codePanel != null) codePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        if (movement != null) movement.enabled = true;
    }

    public void OnConfirmButton() => CheckCode();
    public void OnCloseButton() => CloseKeypad();
}