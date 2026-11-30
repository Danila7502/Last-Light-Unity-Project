using UnityEditor;
using UnityEditor.SceneManagement;

internal static class PlayFromIntro
{
    private const string IntroScenePath = "Assets/Scenes/Intro.unity";

    [InitializeOnLoadMethod]
    private static void Configure()
    {
        EditorApplication.delayCall += SetStartScene;
    }

    private static void SetStartScene()
    {
        var intro = AssetDatabase.LoadAssetAtPath<SceneAsset>(IntroScenePath);
        if (intro != null)
            EditorSceneManager.playModeStartScene = intro;
    }
}