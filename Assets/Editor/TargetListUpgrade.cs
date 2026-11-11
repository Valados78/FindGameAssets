using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Сохраняет интерфейс прямо в сцене, не меняя состав и точки уровней.
public static class TargetListUpgrade
{
    public static void RunAndSmoke()
    {
        Run();
        GameVerification.RunTargetListSmoke();
    }

    [MenuItem("Hidden Object/Apply compact target list")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        ApplyToOpenScene();
        ItemTextureQuality.Apply();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("INTERFACE_UPGRADE_OK");
    }

    public static void ApplyToOpenScene()
    {
        var ui = Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
        ui.ApplyInterfaceLayout();
        ui.ShowMenu();
        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
    }
}
