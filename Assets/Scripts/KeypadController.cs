using UnityEngine;
using TMPro;

public class KeypadController : MonoBehaviour
{
    public static bool IsPanelOpen = false; 

    [Header("Код")]
    public int[] correctCode = new int[] { 3, 7, 1 };

    [Header("UI")]
    public GameObject codePanel;
    public TMP_InputField[] inputFields;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioClip openPanelSound; // 1. Звук нажатия/открытия панели
    public AudioClip errorSound;     // 2. Звук неверного кода (глухой)
    public AudioClip successSound;   // 3. Звук верного кода (щелчок замка)

    [Header("Связи")]
    public CrateLid linkedLid; 

    void Start()
    {
        // Гарантируем наличие AudioSource
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        // Звуки интерфейса обычно делают 2D, чтобы они были четко слышны
        audioSource.spatialBlend = 0f; 

        if (codePanel != null) codePanel.SetActive(false);
        foreach (var field in inputFields)
        {
            if (!field) continue;
            field.characterLimit = 1;
            field.readOnly = true;
        }
    }

    // Handle a complete frame of input in order, even when two digits arrive together.
    public static int ClosedFrame = -1;
    void Update()
    {
        if (!IsPanelOpen || !codePanel.activeInHierarchy) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { CloseKeypad(); return; }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (!IsInvoking(nameof(CloseKeypad))) CheckCode();
            return;
        }
        string keys = Input.inputString;
        if (Input.GetKeyDown(KeyCode.Delete) || (Input.GetKeyDown(KeyCode.Backspace) && !keys.Contains("\b")))
            keys += "\b";
        if (keys.Length == 0) return;
        var selected = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        int index = System.Array.FindIndex(inputFields, f => f && f.gameObject == selected);
        if (index < 0) return;
        foreach (char key in keys)
        {
            if (key >= '0' && key <= '9')
            {
                inputFields[index].text = key.ToString();
                index = Mathf.Min(index + 1, inputFields.Length - 1);
            }
            else if (key == '\b')
            {
                bool empty = inputFields[index].text.Length == 0;
                inputFields[index].text = "";
                index = Mathf.Max(0, index - 1);
                if (empty) inputFields[index].text = "";
            }
            else continue;
            inputFields[index].Select();
            inputFields[index].ActivateInputField();
        }
    }

    public void OpenKeypad()
    {
        if (linkedLid != null && linkedLid.isUnlocked) return;

        if (codePanel != null)
        {
            // 1. Проигрываем звук открытия панели
            if (audioSource != null && openPanelSound != null)
            {
                audioSource.PlayOneShot(openPanelSound);
            }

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
        // 3. Проигрываем звук успеха (щелчок)
        if (audioSource != null && successSound != null) 
        {
            audioSource.PlayOneShot(successSound);
        }

        ThoughtsManager.TriggerThought("crate_opened");

        if (linkedLid != null) 
        {
            linkedLid.UnlockAndOpen(); // Тут сработает звук открытия самого ящика
        }
        
        // Небольшая задержка перед закрытием панели, чтобы игрок услышал щелчок
        Invoke(nameof(CloseKeypad), 0.5f);
    }

    void PlayError()
    {
        // 2. Проигрываем звук ошибки
        if (audioSource != null && errorSound != null) 
        {
            audioSource.PlayOneShot(errorSound);
        }
        
        foreach (var field in inputFields) if (field != null) field.text = "";
        if (inputFields.Length > 0 && inputFields[0] != null) inputFields[0].Select();
    }

    public void CloseKeypad()
    {
        CancelInvoke(nameof(CloseKeypad));
        ClosedFrame = Time.frameCount;
        IsPanelOpen = false;
        if (codePanel != null) codePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        if (movement != null) movement.enabled = true;
    }

    public void OnConfirmButton() { if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter)) CheckCode(); }
    public void OnCloseButton() => CloseKeypad();
}
