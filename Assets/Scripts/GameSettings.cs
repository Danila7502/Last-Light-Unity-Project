using UnityEngine;

public static class GameSettings
{
    private const string VolumeKey = "settings.volume";
    private const string SensitivityKey = "settings.sensitivity";
    private const string DisplayKey = "settings.fullscreen";
    private const string QualityKey = "settings.quality";
    private const string InvertMouseKey = "settings.invertMouse";
    private const string FOVKey = "settings.fov";
    private const string BrightnessKey = "settings.brightness";

    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
    public static float Sensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), 0.4f, 2.5f);
    public static bool FullScreen => PlayerPrefs.GetInt(DisplayKey, Screen.fullScreen ? 1 : 0) != 0;
    public static int Quality => Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()),
        0, QualitySettings.names.Length - 1);
    public static bool InvertMouse => PlayerPrefs.GetInt(InvertMouseKey, 0) != 0;
    public static float FieldOfView => Mathf.Clamp(PlayerPrefs.GetFloat(FOVKey, 75f), 60f, 110f);
    public static float Brightness => Mathf.Clamp(PlayerPrefs.GetFloat(BrightnessKey, 1f), 0.5f, 1.5f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        AudioListener.volume = Volume;
        if (PlayerPrefs.HasKey(DisplayKey))
            Screen.fullScreen = FullScreen;
        if (PlayerPrefs.HasKey(QualityKey))
            QualitySettings.SetQualityLevel(Quality);
    }

    public static void SetVolume(float value)
    {
        PlayerPrefs.SetFloat(VolumeKey, value);
        AudioListener.volume = value;
    }

    public static void SetSensitivity(float value) => PlayerPrefs.SetFloat(SensitivityKey, value);

    public static void SetFullScreen(bool value)
    {
        PlayerPrefs.SetInt(DisplayKey, value ? 1 : 0);
        Screen.fullScreen = value;
    }

    public static void SetQuality(int value)
    {
        PlayerPrefs.SetInt(QualityKey, value);
        QualitySettings.SetQualityLevel(value);
    }

    public static void SetInvertMouse(bool value)
    {
        PlayerPrefs.SetInt(InvertMouseKey, value ? 1 : 0);
    }

    public static void SetFieldOfView(float value)
    {
        PlayerPrefs.SetFloat(FOVKey, value);
        if (Camera.main != null)
        {
            Camera.main.fieldOfView = value;
        }
    }

    public static void SetBrightness(float value)
    {
        PlayerPrefs.SetFloat(BrightnessKey, value);
        BrightnessController.ApplyBrightness(value);
    }
}