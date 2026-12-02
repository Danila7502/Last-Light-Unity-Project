using UnityEngine;

public class BrightnessController : MonoBehaviour
{
    private static BrightnessController instance;
    private static float currentBrightness = 1f;

    private void Awake()
    {
        instance = this;
        currentBrightness = GameSettings.Brightness;
    }

    private void OnGUI()
    {
        if (currentBrightness >= 1f) return;

        // Затемнение: рисуем полупрозрачный чёрный прямоугольник
        float alpha = 1f - currentBrightness;
        Color color = new Color(0f, 0f, 0f, alpha);
        
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    public static void ApplyBrightness(float brightness)
    {
        currentBrightness = brightness;
    }
}