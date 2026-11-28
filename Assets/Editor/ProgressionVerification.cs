using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ProgressionVerification
{
    private const string Armed = "HiddenObject.ProgressionSmoke";
    private static readonly List<string> checks = new();
    private static readonly List<string> errors = new();
    private static double next,deadline;
    private static int stage;
    private static GameManager manager;

    static ProgressionVerification()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += (message,stack,type) =>
        {
            if (SessionState.GetBool(Armed,false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) errors.Add(message);
        };
    }

    public static void Run()
    {
        Directory.CreateDirectory("TestResults");
        try
        {
            CheckFiles();
            File.WriteAllLines("TestResults/ProgressFiles.txt",checks);
            SessionState.SetBool(Armed,true);
            EditorApplication.isPlaying = true;
        }
        catch (Exception e) { Finish(e); }
    }

    private static void CheckFiles()
    {
        var levels = Enumerable.Range(1,8).Select(i => AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Scripts/Data/Level_"+i.ToString("00")+".asset")).ToArray();
        Check(levels.All(x=>x!=null && x.TryValidate(out _)) && levels.Select(x=>x.levelId).Distinct().Count()==8,"Eight valid office levels with unique stable IDs");
        var progress = new GameProgress(Path.GetFullPath("TestResults/ProgressionChecks"));
        Check(progress.Reset() && progress.IsUnlocked(0,levels) && !progress.IsUnlocked(1,levels),"Fresh profile opens only the first level");
        Check(progress.Complete(levels[0].levelId) && progress.IsUnlocked(1,levels) && !progress.IsUnlocked(2,levels),"Winning first level opens only the next");
        Check(progress.SetDeveloperMode(true) && progress.IsUnlocked(7,levels),"Developer mode bypasses all locks");
        progress.Complete(levels[7].levelId);
        var reloaded = new GameProgress(Path.GetDirectoryName(progress.FilePath));
        Check(reloaded.DeveloperMode && reloaded.IsCompleted(levels[0].levelId) && reloaded.IsCompleted(levels[7].levelId),"JSON round-trip preserves progress and setting");
        Check(reloaded.SetDeveloperMode(false) && !reloaded.IsUnlocked(7,levels) && !reloaded.IsUnlocked(2,levels),"Turning developer mode off restores the entire prerequisite chain");
        File.WriteAllText(progress.FilePath,"broken json");
        var recovered = new GameProgress(Path.GetDirectoryName(progress.FilePath));
        Check(recovered.RecoveredFromBackup && recovered.IsCompleted(levels[0].levelId),"Corrupt main file recovers from backup");
        Check(recovered.Reset(),"Reset writes fresh progress");
        File.WriteAllText(progress.FilePath,"broken json");
        var reset = new GameProgress(Path.GetDirectoryName(progress.FilePath));
        Check(!reset.DeveloperMode && !reset.IsCompleted(levels[0].levelId) && !reset.IsUnlocked(1,levels),"Backup cannot resurrect reset progress");
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Armed,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (deadline==0) { deadline=EditorApplication.timeSinceStartup+60; next=EditorApplication.timeSinceStartup+.5; }
        if (EditorApplication.timeSinceStartup<next) return;
        next=EditorApplication.timeSinceStartup+.2;
        try
        {
            if (EditorApplication.timeSinceStartup>deadline) throw new Exception("Progression test timed out");
            if (errors.Count>0) throw new Exception(string.Join("\n",errors));
            switch(stage++)
            {
                case 0:
                    manager=Object.FindFirstObjectByType<GameManager>();
                    Check(manager.Levels.Count==8 && manager.ResetProgress(),"Eight levels loaded and isolated editor profile reset");
                    Click("PlayButton");
                    Check(GameObject.Find("LevelButton_0").GetComponent<Button>().interactable && !GameObject.Find("LevelButton_1").GetComponent<Button>().interactable,"Locked buttons are disabled");
                    Check(!manager.StartLevel(1),"Direct level-start call cannot bypass locks");
                    Check(manager.StartLevel(0),"First level starts");
                    foreach(var item in manager.SpawnedItems.Where(x=>x.CanCollect).ToArray())
                        ExecuteEvents.Execute(item.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
                    Check(manager.Session.State==LevelState.Won && manager.Progress.IsCompleted(manager.Levels[0].levelId),"Victory saves completion immediately");
                    var loaded=new GameProgress(Path.GetDirectoryName(manager.Progress.FilePath));
                    Check(loaded.IsUnlocked(1,manager.Levels) && !loaded.IsUnlocked(2,manager.Levels),"Restarted profile keeps sequential unlock");
                    manager.ReturnToMenu();
                    Click("SettingsButton");
                    break;
                case 1:
                    var toggle=GameObject.Find("DeveloperModeToggle").GetComponent<Toggle>();
                    toggle.isOn=true;
                    Check(manager.Progress.DeveloperMode && new GameProgress(Path.GetDirectoryName(manager.Progress.FilePath)).DeveloperMode,"Developer toggle is saved");
                    Click("SettingsBackButton"); Click("PlayButton");
                    Check(Enumerable.Range(0,8).All(i=>GameObject.Find("LevelButton_"+i).GetComponent<Button>().interactable),"Developer mode enables all eight buttons");
                    Check(manager.StartLevel(7),"Developer can launch last level");
                    manager.ReturnToMenu(); Click("SettingsButton");
                    GameObject.Find("DeveloperModeToggle").GetComponent<Toggle>().isOn=false;
                    Check(!manager.StartLevel(7),"Disabling developer mode closes unearned levels");
                    Click("ResetProgressButton"); Click("CancelResetButton");
                    Check(manager.Progress.IsCompleted(manager.Levels[0].levelId),"Cancel reset preserves progress");
                    Click("ResetProgressButton"); Click("ConfirmResetButton");
                    Check(!manager.Progress.DeveloperMode && !manager.Progress.IsCompleted(manager.Levels[0].levelId) && !manager.Progress.IsUnlocked(1,manager.Levels),"Confirmed reset restores first-level-only state");
                    GameVerification.Capture("progress-settings");
                    Click("SettingsBackButton"); Click("PlayButton");
                    GameVerification.Capture("progress-levels");
                    Finish(null);
                    break;
            }
        }
        catch(Exception e) { Finish(e); }
    }

    private static void Click(string name)
    {
        var button=GameObject.Find(name)?.GetComponent<Button>();
        if (button==null || !button.interactable) throw new Exception("Missing button: "+name);
        ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    }

    private static void Check(bool condition,string label)
    {
        if (!condition) throw new Exception("FAILED: "+label);
        checks.Add("PASS: "+label);
    }

    private static void Finish(Exception error)
    {
        SessionState.SetBool(Armed,false);
        File.WriteAllLines("TestResults/Progression.txt",checks);
        if(error!=null) { File.AppendAllText("TestResults/Progression.txt",error.ToString()); Debug.LogException(error); }
        else Debug.Log("PROGRESSION_VERIFICATION_OK");
        EditorApplication.isPlaying=false;
        if(Application.isBatchMode) EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
    }
}
