using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Запуск: Unity -batchmode -projectPath ... -executeMethod GameVerification.Run
// Без -quit: проверка сама завершает процесс после выхода из Play Mode.
[InitializeOnLoad]
public static class GameVerification
{
    private const string Armed = "HiddenObject.Verification";
    private static readonly List<string> checks = new();
    private static readonly List<string> errors = new();
    private static double deadline, next;
    private static int stage;
    private static GameManager manager;
    private static Mouse mouse;
    private static InputSettings.BackgroundBehavior originalBackground;
    private static InputSettings.EditorInputBehaviorInPlayMode originalEditorInput;
    private static bool inputSettingsChanged;
    private static Vector2 mousePosition;
    private static float wonTime;

    static GameVerification()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += Log;
    }

    [MenuItem("Hidden Object/Run verification (exits batch editor only)")]
    public static void Run() => Start(false);

    public static void RunTargetListSmoke() => Start(true);

    private static void Start(bool targetListOnly)
    {
        SessionState.SetBool("HiddenObject.TargetListOnly", targetListOnly);
        Directory.CreateDirectory("TestResults");
        File.Delete("TestResults/Failure.txt");
        File.Delete("TestResults/Success.txt");
        checks.Clear(); errors.Clear();
        stage=0; deadline=0; next=0;
        try
        {
            Rules();
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(x => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject)==0), "Scene has no missing scripts");
            Check(Object.FindObjectsByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(FindObjectsSortMode.None).Length == 1, "One input module");
            File.WriteAllLines("TestResults/Rules.txt", checks);
            SessionState.SetBool(Armed,true);
            EditorApplication.isPlaying = true;
        }
        catch(Exception e) { Fail(e); }
    }

    private static void Rules()
    {
        var level = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Scripts/Data/Level_01.asset");
        var timed = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Scripts/Data/Level_02.asset");
        Check(level.TryValidate(out string calmError),"Calm level valid: " + calmError);
        Check(timed.TryValidate(out string timedError),"Timed level valid: " + timedError);
        var session = new LevelSession();
        session.Begin(level); session.Tick(9999);
        Check(session.State == LevelState.Playing,"Unlimited level never times out");
        var stranger = ScriptableObject.CreateInstance<ItemData>();
        Check(!session.TryCollect(null,1) && !session.TryCollect(stranger,1),"Invalid targets rejected");
        Object.DestroyImmediate(stranger);
    }

    private static void Update()
    {
        if(!SessionState.GetBool(Armed,false)) return;
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if(deadline==0) { deadline=EditorApplication.timeSinceStartup+120; next=EditorApplication.timeSinceStartup+1; }
        if(EditorApplication.timeSinceStartup>deadline) { Fail(new Exception("Play Mode timeout")); return; }
        if(EditorApplication.timeSinceStartup<next) return;
        next=EditorApplication.timeSinceStartup+.3;
        try
        {
            if(errors.Count>0) throw new Exception(string.Join("\n",errors));
            if(SessionState.GetBool("HiddenObject.TargetListOnly", false))
            {
                UpdateTargetListSmoke();
                return;
            }
            switch(stage++)
            {
                case 0:
                    originalBackground=InputSystem.settings.backgroundBehavior;
                    originalEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
                    inputSettingsChanged=true;
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    manager=Object.FindFirstObjectByType<GameManager>();
                    Check(manager!=null && manager.Session.State==LevelState.Menu,"Starts in menu");
                    Check(GameObject.Find("LevelButton_0")!=null && GameObject.Find("LevelButton_1")!=null,"Both level buttons created");
                    Check(!manager.StartLevel(-1) && !manager.StartLevel(manager.Levels.Count),"Invalid level indices rejected");
                    mouse=InputSystem.AddDevice<Mouse>("VerificationMouse");
                    Capture("menu");
                    ClickButton("LevelButton_0");
                    break;
                case 1:
                    Check(manager.Session.State==LevelState.Playing && manager.SpawnedItems.Count==manager.Levels[0].targetItems.Count,"Menu opens calm level");
                    Check(Object.FindObjectsByType<TargetRow>(FindObjectsSortMode.None).Length==manager.Levels[0].targetItems.Distinct().Count(),"Target rows match level data");
                    Check(Application.targetFrameRate==60,"Frame rate capped at 60");
                    CheckCamera();
                    CheckPlacement();
                    Capture("level");
                    var first=manager.SpawnedItems[0];
                    first.OnPointerClick(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Right});
                    Check(manager.Session.FoundCount==0 && first.gameObject.activeSelf,"Right click ignored");
                    mousePosition=Camera.main.WorldToScreenPoint(first.transform.position);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=mousePosition});
                    break;
                case 2:
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=mousePosition}.WithButton(MouseButton.Left));
                    break;
                case 3:
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=mousePosition});
                    break;
                case 4:
                    Check(manager.Session.FoundCount==1 && !manager.SpawnedItems[0].gameObject.activeSelf,"Input System mouse click collects world object");
                    ClickItem(manager.SpawnedItems[0]);
                    Check(manager.Session.FoundCount==1,"Inactive object cannot be collected again");
                    foreach(var item in manager.SpawnedItems.Skip(1)) RaycastClick(item);
                    Check(manager.Session.State==LevelState.Won && GameObject.Find("ResultOverlay")!=null,"Collecting all items opens victory overlay");
                    wonTime=manager.Session.TimeRemaining; manager.Tick(10000);
                    Check(manager.Session.State==LevelState.Won && manager.Session.TimeRemaining==wonTime,"Game manager stops on victory");
                    Capture("victory");
                    ClickButton("ResultRetryButton");
                    break;
                case 5:
                    Check(manager.Session.State==LevelState.Playing && manager.Session.FoundCount==0 && manager.SpawnedItems.All(i=>i.gameObject.activeSelf),"Retry recreates all items");
                    Check(GameObject.Find("ResultOverlay")==null,"Retry closes result overlay");
                    ClickButton("MenuButton");
                    break;
                case 6:
                    Check(manager.Session.State==LevelState.Menu && manager.SpawnedItems.Count==0,"Return to menu clears items");
                    ClickButton("LevelButton_1");
                    break;
                case 7:
                    Check(manager.CurrentLevelIndex==1 && manager.SpawnedItems.Count==6,"Timed level spawns six items");
                    CheckPlacement(); CheckCamera();
                    Check(Object.FindObjectsByType<TargetRow>(FindObjectsSortMode.None).Length==3,"Repeated targets grouped in three rows");
                    RaycastClick(manager.SpawnedItems[0]);
                    Check(manager.Session.Remaining(manager.SpawnedItems[0].ItemData)==1,"Duplicate target UI keeps remaining count");
                    manager.Tick(1000);
                    Check(manager.Session.State==LevelState.Lost && GameObject.Find("ResultOverlay")!=null,"Timeout opens defeat overlay");
                    break;
                case 8:
                    var blocked=manager.SpawnedItems[1];
                    var results=Raycast(blocked);
                    Check(results.Count>0 && results[0].gameObject.GetComponentInParent<Canvas>()!=null,"Overlay blocks world raycasts");
                    ClickItem(blocked); Check(manager.Session.FoundCount==1 && blocked.gameObject.activeSelf,"No collecting after defeat");
                    Capture("defeat");
                    ClickButton("ResultRetryButton");
                    break;
                case 9:
                    Check(manager.Session.State==LevelState.Playing && manager.Session.FoundCount==0 && manager.Session.TimeRemaining>0,"Timed retry resets clock");
                    break;
                case 10:
                    Check(Object.FindObjectsByType<HiddenObjectItem>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==6,"Retries leave no stale objects");
                    Check(Object.FindObjectsByType<TargetRow>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==3,"Retries leave no stale UI rows");
                    foreach(var item in manager.SpawnedItems) RaycastClick(item);
                    Check(manager.Session.State==LevelState.Won,"Timed level also winnable");
                    ClickButton("ResultMenuButton");
                    break;
                case 11:
                    Check(manager.Session.State==LevelState.Menu,"Result returns to menu");
                    Finish();
                    break;
            }
        }
        catch(Exception e) { Fail(e); }
    }

    private static void UpdateTargetListSmoke()
    {
        switch(stage++)
        {
            case 0:
                manager=Object.FindFirstObjectByType<GameManager>();
                Check(GameObject.Find("PlayButton")!=null && GameObject.Find("SettingsButton")!=null && GameObject.Find("QuitButton")!=null,"Main menu has levels, settings and quit");
                ClickButton("SettingsButton");
                Check(GameObject.Find("Settings")!=null,"Settings opens a separate screen");
                ClickButton("SettingsBackButton");
                ClickButton("PlayButton");
                Check(GameObject.Find("LevelSelection")!=null && GameObject.Find("LevelButton_0")!=null,"Level selection lists available levels");
                ClickButton("LevelsBackButton");
                Check(GameObject.Find("MainMenu")!=null && GameObject.Find("LevelSelection")==null,"Back returns to main menu");
                ClickButton("PlayButton");
                Check(manager.Levels[0].targetDisplayMode==TargetDisplayMode.Names && manager.StartLevel(0),"Level 01 starts in names-only mode");
                break;
            case 1:
                CheckTargetRows(TargetDisplayMode.Names);
                CheckCamera();
                var side=Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Single(x=>x.name=="Sidebar");
                Check(Mathf.Approximately(side.rect.width,UIManager.SidebarWidth) && side.anchorMax.x==0,"Sidebar is fixed at 160 canvas pixels");
                var scroll=Object.FindFirstObjectByType<ScrollRect>();
                Check(scroll!=null && scroll.vertical && !scroll.horizontal && scroll.content!=null && scroll.viewport.GetComponent<RectMask2D>()!=null,"Vertical target list supports clipped scrolling");
                Check(GameObject.Find("Instructions")==null && GameObject.Find("Timer")==null,"Explanations and unlimited timer removed from HUD");
                Capture("targets-names");
                var originalTop=scroll.viewport.anchorMax;
                scroll.viewport.anchorMax=new Vector2(originalTop.x,scroll.viewport.anchorMin.y+.1f);
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition=0;
                Canvas.ForceUpdateCanvases();
                Check(scroll.content.anchoredPosition.y>1,"Overflowing list scrolls to its bottom");
                scroll.viewport.anchorMax=originalTop;
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition=1;
                var first=manager.SpawnedItems[0];
                RaycastClick(first);
                Check(manager.Session.FoundCount==1,"Collection updates progress in words mode");
                foreach(var item in manager.SpawnedItems.Skip(1)) ClickItem(item);
                Check(manager.Session.State==LevelState.Won,"Words mode can be completed");
                manager.Retry();
                Check(manager.Session.FoundCount==0,"Restart resets target list");
                manager.ReturnToMenu();
                Check(manager.StartLevel(1),"Picture level starts");
                break;
            case 2:
                CheckTargetRows(TargetDisplayMode.Pictures);
                Capture("targets-pictures");
                var data=manager.SpawnedItems[0].ItemData;
                int before=manager.Session.Remaining(data);
                RaycastClick(manager.SpawnedItems[0]);
                Check(manager.Session.Remaining(data)==before-1,"Picture mode updates repeated item count");
                var decorationObject=new GameObject("Verification decoration",typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(HiddenObjectItem));
                var decoration=decorationObject.GetComponent<HiddenObjectItem>();
                decoration.Initialize(manager,data,false);
                int collected=manager.Session.FoundCount;
                ClickItem(decoration);
                Check(!decoration.CanCollect && !decoration.GetComponent<Collider2D>().enabled && manager.Session.FoundCount==collected,"Decoration is not clickable and cannot change target progress");
                Object.Destroy(decorationObject);
                manager.ReturnToMenu();
                Check(manager.Session.State==LevelState.Menu,"Return to menu works");
                Finish();
                break;
        }
    }

    private static void CheckTargetRows(TargetDisplayMode mode)
    {
        var rows=Object.FindObjectsByType<TargetRow>(FindObjectsSortMode.None);
        var level=manager.Levels[manager.CurrentLevelIndex];
        Check(rows.Length==level.targetItems.Distinct().Count(),"Every target type has one row");
        bool correct=rows.All(row=>
        {
            var icon=row.GetComponentInChildren<Image>(true);
            var label=row.GetComponentInChildren<Text>(true);
            return mode==TargetDisplayMode.Names
                ? !icon.gameObject.activeSelf && level.targetItems.Any(item=>label.text.StartsWith(item.displayName,StringComparison.Ordinal))
                : icon.gameObject.activeSelf && icon.sprite!=null && (label.text=="" || label.text.StartsWith("× ",StringComparison.Ordinal));
        });
        Check(correct,mode==TargetDisplayMode.Names ? "Names shown without pictures" : "Pictures shown without names");
    }

    private static void CheckCamera()
    {
        var camera=Camera.main;
        var fitter=camera.GetComponent<CameraFitter>();
        float original=camera.aspect;
        foreach(float aspect in new[]{1f,2.4f})
        {
            camera.aspect=aspect; fitter.Fit();
            var bounds=Object.FindFirstObjectByType<SpriteRenderer>().bounds;
            foreach(var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if(renderer.gameObject.name!="Background") continue;
                bounds=renderer.bounds;
            }
            var min=camera.WorldToViewportPoint(bounds.min); var max=camera.WorldToViewportPoint(bounds.max);
            Check(min.x<=.001f && min.y<=.001f && max.x>=.999f && max.y>=.999f,"Background covers viewport at aspect "+aspect);
            bool itemsVisible=manager.SpawnedItems.All(item=>
            {
                var b=item.GetComponent<SpriteRenderer>().bounds;
                var a=camera.WorldToViewportPoint(b.min);
                var z=camera.WorldToViewportPoint(b.max);
                return a.x>=-.001f && a.y>=-.001f && z.x<=1.001f && z.y<=1.001f;
            });
            Check(itemsVisible,"All items remain on screen after resize");
        }
        camera.aspect=original; fitter.Fit();
    }

    private static void CheckPlacement()
    {
        var bounds=GameObject.Find("Background").GetComponent<SpriteRenderer>().bounds;
        var renderers=manager.SpawnedItems.Select(i=>i.GetComponent<SpriteRenderer>()).ToArray();
        bool inside=true, separate=true;
        for(int i=0;i<renderers.Length;i++)
        {
            var b=renderers[i].bounds;
            inside &= b.min.x>=bounds.min.x && b.min.y>=bounds.min.y && b.max.x<=bounds.max.x && b.max.y<=bounds.max.y;
            for(int j=0;j<i;j++) separate &= !b.Intersects(renderers[j].bounds);
        }
        Check(inside && separate,"Items inside background without overlap");
    }
    private static List<RaycastResult> Raycast(HiddenObjectItem item)
    {
        Physics2D.SyncTransforms(); Canvas.ForceUpdateCanvases();
        var data=new PointerEventData(EventSystem.current){position=Camera.main.WorldToScreenPoint(item.transform.position),button=PointerEventData.InputButton.Left};
        var results=new List<RaycastResult>(); EventSystem.current.RaycastAll(data,results); return results;
    }
    private static void RaycastClick(HiddenObjectItem item)
    {
        var results=Raycast(item);
        Check(results.Count>0 && results[0].gameObject==item.gameObject,"World object reachable through EventSystem");
        ClickItem(item);
    }
    private static void ClickItem(HiddenObjectItem item) => ExecuteEvents.Execute(item.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    private static void ClickButton(string name)
    {
        var button=GameObject.Find(name)?.GetComponent<Button>();
        Check(button!=null && button.interactable,"Button available: "+name);
        ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    }
    internal static void Capture(string name)
    {
        var camera=Camera.main;
        var canvas=Object.FindFirstObjectByType<Canvas>();
        var target=new RenderTexture(1280,800,24);
        var oldTarget=camera.targetTexture;
        int oldMask=camera.cullingMask;
        float oldAspect=camera.aspect;
        var uiCamera=new GameObject("Verification UI camera").AddComponent<Camera>();
        var pixels=new Texture2D(1280,800,TextureFormat.RGBA32,false);
        var active=RenderTexture.active;
        try
        {
            target.Create(); RenderTexture.active=target; GL.Clear(true,true,new Color(.075f,.16f,.18f));
            camera.targetTexture=target; camera.cullingMask=~(1<<5); camera.aspect=1280*camera.rect.width/800;
            camera.GetComponent<CameraFitter>().Fit(); camera.Render();
            RenderTexture.active=target; pixels.ReadPixels(new Rect(0,0,1280,800),0,0); pixels.Apply();
            var worldPixels=pixels.GetPixels();
            uiCamera.targetTexture=target; uiCamera.clearFlags=CameraClearFlags.SolidColor; uiCamera.backgroundColor=Color.clear;
            uiCamera.cullingMask=1<<5; uiCamera.orthographic=true;
            uiCamera.nearClipPlane=.1f; uiCamera.farClipPlane=20;
            canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=uiCamera; canvas.planeDistance=1;
            Canvas.ForceUpdateCanvases(); uiCamera.Render();
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,1280,800),0,0); pixels.Apply();
            var uiPixels=pixels.GetPixels();
            for(int i=0;i<uiPixels.Length;i++)
            {
                float alpha=uiPixels[i].a;
                uiPixels[i]=uiPixels[i]+worldPixels[i]*(1-alpha);
                uiPixels[i].a=1;
            }
            pixels.SetPixels(uiPixels); pixels.Apply();
            File.WriteAllBytes("TestResults/"+name+".png",pixels.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.worldCamera=null;
            camera.targetTexture=oldTarget; camera.cullingMask=oldMask; camera.aspect=oldAspect;
            camera.GetComponent<CameraFitter>().Fit(); Canvas.ForceUpdateCanvases();
            RenderTexture.active=active;
            Object.DestroyImmediate(uiCamera.gameObject); Object.DestroyImmediate(pixels); target.Release(); Object.DestroyImmediate(target);
        }
    }
    private static void Check(bool condition,string label)
    {
        if(!condition) throw new Exception("FAILED: "+label);
        checks.Add("PASS: "+label);
    }
    private static void Log(string message,string stack,LogType type)
    {
        if(SessionState.GetBool(Armed,false) && (type==LogType.Error || type==LogType.Exception || type==LogType.Assert)) errors.Add(message+"\n"+stack);
    }
    private static void Fail(Exception e)
    {
        RestoreInput();
        Directory.CreateDirectory("TestResults");
        File.WriteAllText("TestResults/Failure.txt",e.ToString());
        File.WriteAllLines("TestResults/PlayMode.txt",checks);
        SessionState.SetBool(Armed,false);
        Debug.LogException(e);
        if(EditorApplication.isPlaying) EditorApplication.isPlaying=false;
        if(Application.isBatchMode) EditorApplication.delayCall+=()=>EditorApplication.Exit(1);
    }
    private static void Finish()
    {
        if(mouse!=null) InputSystem.RemoveDevice(mouse);
        RestoreInput();
        SessionState.SetBool(Armed,false);
        File.WriteAllLines("TestResults/PlayMode.txt",checks);
        File.WriteAllText("TestResults/Success.txt","All rules and Play Mode checks passed; no runtime errors.\nPlay Mode assertions: "+checks.Count);
        Debug.Log("GAME_VERIFICATION_OK: "+checks.Count+" Play Mode assertions");
        EditorApplication.isPlaying=false;
        if(Application.isBatchMode) EditorApplication.delayCall+=()=>EditorApplication.Exit(0);
    }

    private static void RestoreInput()
    {
        if(!inputSettingsChanged) return;
        InputSystem.settings.backgroundBehavior=originalBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode=originalEditorInput;
        inputSettingsChanged=false;
    }

    public static void Build()
    {
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/SampleScene.unity"},
            locationPathName="Build/ItemSearch.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Player build failed: "+result.summary.result);
        Debug.Log("PLAYER_BUILD_OK: "+result.summary.totalSize+" bytes");
    }
}
