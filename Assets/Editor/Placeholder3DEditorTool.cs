#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Placeholder3DEditorTool
{
    [MenuItem("Tools/Convert Scene to Cartoon 3D Assets (Reset Defaults)")]
    public static void ConvertActiveSceneTo3D()
    {
        AssetDatabase.Refresh();
        Placeholder3DBuilder.ConvertEntireScene(forceRebuild: true);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Rebuilt scene with default Cartoon 3D assets! Save the scene (Ctrl+S) to keep Edit Mode visuals.");
    }

    [MenuItem("Tools/Fix Invisible 3D Materials (Apply Cartoon Shader)")]
    public static void FixInvisible3DMaterials()
    {
        int count = Placeholder3DBuilder.FixIncompatible3DMaterialsInScene();
        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
        Debug.Log($"Converted {count} incompatible 3D material(s) to Custom/CartoonToon3D so they render in URP 2D!");
    }
}
#endif
