using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SpawnPointUpgrade
{
    public static void RunAndVerify()
    {
        foreach(string guid in AssetDatabase.FindAssets("t:LevelData",new[]{"Assets/Scripts/Data"}))
        {
            var level=AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(guid));
            if(!level.TryValidate(out string error)) throw new System.Exception(level.name+": "+error);
            EditorUtility.SetDirty(level);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SpawnPointVerification.Run();
    }
}
