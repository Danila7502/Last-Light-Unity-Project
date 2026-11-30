using UnityEditor;
using UnityEditor.SceneManagement;

public static class ResetPlayMode
{
    [MenuItem("Tools/Reset Play Mode Start Scene")]
    static void Reset() => EditorSceneManager.playModeStartScene = null;
}