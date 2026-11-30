using UnityEngine;

public static class GameSettings
{
    private const string VolumeKey = "settings.volume";
    private const string SensitivityKey = "settings.sensitivity";
    private const string DisplayKey = "settings.fullscreen";
    private const string QualityKey = "settings.quality";

    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
    public static float Sensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), 0.4f, 2.5f);
    public static bool FullScreen => PlayerPrefs.GetInt(DisplayKey, Screen.fullScreen ? 1 : 0) != 0;
    public static int Quality => Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()),
        0, QualitySettings.names.Length - 1);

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
}
