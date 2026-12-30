#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Placeholder3DEditorTool
{
    [MenuItem("Tools/Convert Scene to Cartoon 3D Assets")]
    public static void ConvertActiveSceneTo3D()
    {
        AssetDatabase.Refresh();
        Placeholder3DBuilder.ConvertEntireScene();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Converted active scene to Cartoon 3D assets! Save the scene (Ctrl+S) to keep Edit Mode visuals.");
    }
}
#endif
