#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Placeholder3DEditorTool
{
    [MenuItem("Tools/Convert Scene to 3D Placeholders")]
    public static void ConvertActiveSceneTo3D()
    {
        Placeholder3DBuilder.ConvertEntireScene();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Converted active scene to 3D placeholder models! Save the scene (Ctrl+S) to keep Edit Mode visuals.");
    }
}
#endif
