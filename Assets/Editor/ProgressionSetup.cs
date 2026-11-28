using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ProgressionSetup
{
    [MenuItem("Hidden Object/Install eight office levels and progress")]
    public static void Run()
    {
        var levels = new LevelData[8];
        for (int i = 0; i < levels.Length; i++)
        {
            string path = "Assets/Scripts/Data/Level_" + (i+1).ToString("00") + ".asset";
            bool exists = File.Exists(path);
            bool hadId = exists && File.ReadAllText(path).Contains("  levelId:");
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (level == null)
            {
                level = Object.Instantiate(levels[0]);
                level.name = "Level_" + (i+1).ToString("00");
                level.displayName = "Офис";
                level.targetDisplayMode = i % 2 == 0 ? TargetDisplayMode.Names : TargetDisplayMode.Pictures;
                level.timeLimit = 0;
                AssetDatabase.CreateAsset(level,path);
            }
            if (!hadId) level.levelId = "office-" + (i+1).ToString("00");
            if (!level.TryValidate(out string error)) throw new System.Exception(path + ": " + error);
            EditorUtility.SetDirty(level);
            levels[i] = level;
        }
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var manager = Object.FindFirstObjectByType<GameManager>();
        var serialized = new SerializedObject(manager);
        var entries = serialized.FindProperty("levels");
        entries.arraySize = levels.Length;
        for (int i = 0; i < levels.Length; i++) entries.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var ui = Object.FindFirstObjectByType<UIManager>();
        ui.ApplyInterfaceLayout();
        ui.ShowMenu();
        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("PROGRESSION_SETUP_OK: eight levels");
    }

    public static void RunAndVerify()
    {
        Run();
        ProgressionVerification.Run();
    }
}
