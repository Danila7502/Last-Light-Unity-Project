using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class KeypadUIStyler : MonoBehaviour
{
    // Те же цвета, что в InventoryUI
    private static readonly Color PanelColor = new Color32(23, 31, 32, 248);
    private static readonly Color AccentColor = new Color32(180, 157, 108, 255);
    private static readonly Color BeltEdge = new Color32(194, 181, 145, 120);
    private static readonly Color TextColor = new Color32(237, 227, 202, 255);
    private static readonly Color ButtonColor = new Color32(48, 58, 57, 255);
    private static readonly Color ButtonHoverColor = new Color32(68, 78, 77, 255);

    [Header("Ссылки")]
    public Image panelImage; // Фон панели
    public TMP_InputField[] inputFields; // Поля ввода
    public Button[] buttons; // Кнопки
    public TextMeshProUGUI[] labels; // Текстовые подписи (если есть)

    void Start()
    {
        ApplyStyles();
    }

    void ApplyStyles()
    {
        // Стилизуем фон панели
        if (panelImage != null)
        {
            panelImage.color = PanelColor;

            // Добавляем рамку через Outline
            Outline panelOutline = panelImage.GetComponent<Outline>();
            if (panelOutline == null)
                panelOutline = panelImage.gameObject.AddComponent<Outline>();
            panelOutline.effectColor = AccentColor;
            panelOutline.effectDistance = new Vector2(2f, -2f);
        }

        // Стилизуем поля ввода
        foreach (var field in inputFields)
        {
            if (field == null) continue;

            // Фон поля
            Image fieldImage = field.GetComponent<Image>();
            if (fieldImage != null)
            {
                fieldImage.color = new Color32(18, 26, 27, 200);

                // Рамка поля
                Outline fieldOutline = field.GetComponent<Outline>();
                if (fieldOutline == null)
                    fieldOutline = field.gameObject.AddComponent<Outline>();
                fieldOutline.effectColor = BeltEdge;
                fieldOutline.effectDistance = new Vector2(1f, -1f);
            }

            // Цвет текста
            if (field.textComponent != null)
            {
                field.textComponent.color = TextColor;
            }

            // Цвет плейсхолдера
            if (field.placeholder is TextMeshProUGUI placeholder)
            {
                placeholder.color = new Color32(187, 188, 169, 150);
            }
        }

        // Стилизуем кнопки
        foreach (var button in buttons)
        {
            if (button == null) continue;

            Image buttonImage = button.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = ButtonColor;

                // Рамка кнопки
                Outline buttonOutline = button.GetComponent<Outline>();
                if (buttonOutline == null)
                    buttonOutline = button.gameObject.AddComponent<Outline>();
                buttonOutline.effectColor = AccentColor;
                buttonOutline.effectDistance = new Vector2(1f, -1f);
            }

            // Цвет текста на кнопке
            TextMeshProUGUI buttonText = button.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.color = TextColor;
            }

            // Цвета при наведении и нажатии
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = ButtonHoverColor;
            colors.pressedColor = new Color32(38, 48, 47, 255);
            colors.selectedColor = ButtonColor;
            button.colors = colors;
        }

        // Стилизуем подписи
        foreach (var label in labels)
        {
            if (label != null)
            {
                label.color = TextColor;
            }
        }
    }
}