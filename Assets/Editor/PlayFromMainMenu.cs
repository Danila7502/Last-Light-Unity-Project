using UnityEditor;
using UnityEditor.SceneManagement;

internal static class PlayFromMainMenu
{
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

    [InitializeOnLoadMethod]
    private static void Configure()
    {
        EditorApplication.delayCall += SetStartScene;
    }

    private static void SetStartScene()
    {
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath);
        if (menu != null)
            EditorSceneManager.playModeStartScene = menu;
    }
}
