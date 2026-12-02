using UnityEngine;

public class SettingsUI : MonoBehaviour
{
    private static readonly Color PanelColor = new Color32(23, 31, 32, 248);
    private static readonly Color SlotColor = new Color32(48, 58, 57, 255);
    private static readonly Color AccentColor = new Color32(180, 157, 108, 255);

    private GUIStyle title;
    private GUIStyle body;
    private GUIStyle hint;
    private GUIStyle menuButton;

    private bool initialized = false;

    public void DrawSettings(float width, float height, System.Action onBack)
    {
        if (!initialized)
        {
            CreateStyles();
            initialized = true;
        }

        float panelW = 420f;
        float panelH = 480f;
        var panel = new Rect((width - panelW) / 2f, (height - panelH) / 2f, panelW, panelH);

        Outline(panel, PanelColor, AccentColor);

        GUI.Label(new Rect(panel.x, panel.y + 18f, panel.width, 40f), "Настройки", title);

        Color prev = GUI.color;
        GUI.color = AccentColor;
        GUI.DrawTexture(new Rect(panel.x + 40f, panel.y + 62f, panel.width - 80f, 2f), Texture2D.whiteTexture);
        GUI.color = prev;

        float startY = panel.y + 75f;
        float rowHeight = 50f;
        float labelWidth = 180f;
        float controlWidth = panel.width - 48f - labelWidth;
        float controlX = panel.x + 24f + labelWidth;

        GUI.Label(new Rect(panel.x + 24f, startY, labelWidth, 30f), "Громкость", body);
        float volume = DrawSlider(new Rect(controlX, startY + 5f, controlWidth, 20f), GameSettings.Volume, 0f, 1f);
        if (!Mathf.Approximately(volume, GameSettings.Volume))
            GameSettings.SetVolume(volume);
        startY += rowHeight;

        GUI.Label(new Rect(panel.x + 24f, startY, labelWidth, 30f), "Чувствительность", body);
        float sensitivity = DrawSlider(new Rect(controlX, startY + 5f, controlWidth, 20f), GameSettings.Sensitivity, 0.4f, 2.5f);
        if (!Mathf.Approximately(sensitivity, GameSettings.Sensitivity))
            GameSettings.SetSensitivity(sensitivity);
        startY += rowHeight;

        GUI.Label(new Rect(panel.x + 24f, startY, labelWidth, 30f), "Инверсия мыши", body);
        bool invertMouse = DrawToggle(new Rect(controlX, startY + 5f, 120f, 30f), "Вкл", GameSettings.InvertMouse);
        if (invertMouse != GameSettings.InvertMouse)
            GameSettings.SetInvertMouse(invertMouse);
        startY += rowHeight;

        GUI.Label(new Rect(panel.x + 24f, startY, labelWidth, 30f), "Поле зрения (FOV)", body);
        float fov = DrawSlider(new Rect(controlX, startY + 5f, controlWidth, 20f), GameSettings.FieldOfView, 60f, 110f);
        if (!Mathf.Approximately(fov, GameSettings.FieldOfView))
            GameSettings.SetFieldOfView(fov);
        startY += rowHeight;

        GUI.Label(new Rect(panel.x + 24f, startY, labelWidth, 30f), "Яркость", body);
        float brightness = DrawSlider(new Rect(controlX, startY + 5f, controlWidth, 20f), GameSettings.Brightness, 0.5f, 1.5f);
        if (!Mathf.Approximately(brightness, GameSettings.Brightness))
            GameSettings.SetBrightness(brightness);
        startY += rowHeight;

        GUI.Label(new Rect(panel.x + 24f, startY, labelWidth, 30f), "Полный экран", body);
        bool fullScreen = DrawToggle(new Rect(controlX, startY + 5f, 120f, 30f), "Вкл", GameSettings.FullScreen);
        if (fullScreen != GameSettings.FullScreen)
            GameSettings.SetFullScreen(fullScreen);
        startY += rowHeight;

        GUI.Label(new Rect(panel.x + 24f, startY, labelWidth, 30f), "Качество графики", body);
        string[] levels = QualitySettings.names;
        if (levels.Length > 0)
        {
            string currentQuality = levels[GameSettings.Quality];
            if (DrawTextButton(new Rect(controlX, startY + 5f, controlWidth, 30f), currentQuality))
                GameSettings.SetQuality((GameSettings.Quality + 1) % levels.Length);
        }
        startY += rowHeight + 10f;

        float buttonWidth = 120f;
        float buttonHeight = 40f;
        var backButton = new Rect(panel.x + (panel.width - buttonWidth) / 2f, panel.yMax - 60f, buttonWidth, buttonHeight);
        if (MenuButton("Назад", backButton))
            onBack?.Invoke();
    }

    private float DrawSlider(Rect rect, float value, float min, float max)
    {
        Color prev = GUI.color;
        GUI.color = SlotColor;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = prev;

        DrawOutline(rect, AccentColor);

        return GUI.HorizontalSlider(rect, value, min, max);
    }

    private bool DrawToggle(Rect rect, string label, bool value)
    {
        bool clicked = MenuButton(value ? "✓ " + label : "✗ " + label, rect);
        return clicked ? !value : value;
    }

    private bool DrawTextButton(Rect rect, string label)
    {
        return MenuButton(label, rect);
    }

    private bool MenuButton(string label, Rect rect)
    {
        bool isHovered = rect.Contains(Event.current.mousePosition);
        Color bg = isHovered ? new Color32(62, 74, 73, 255) : SlotColor;
        Color edge = isHovered ? Color.white : AccentColor;

        Outline(rect, bg, edge);
        GUI.Label(rect, label, menuButton);

        if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
        {
            Event.current.Use();
            return true;
        }
        return false;
    }

    private void CreateStyles()
    {
        title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color32(237, 227, 202, 255) }
        };
        body = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color32(234, 228, 211, 255) }
        };
        hint = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            normal = { textColor = new Color32(187, 188, 169, 255) }
        };
        menuButton = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color32(237, 227, 202, 255) }
        };
    }

    private static void Outline(Rect rect, Color background, Color edge)
    {
        Fill(rect, background);
        Fill(new Rect(rect.x, rect.y, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.y + 1f, 1f, rect.height - 2f), edge);
        Fill(new Rect(rect.xMax - 1f, rect.y + 1f, 1f, rect.height - 2f), edge);
    }

    private static void DrawOutline(Rect rect, Color edge)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), edge);
        Fill(new Rect(rect.x, rect.y + 1f, 1f, rect.height - 2f), edge);
        Fill(new Rect(rect.xMax - 1f, rect.y + 1f, 1f, rect.height - 2f), edge);
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}