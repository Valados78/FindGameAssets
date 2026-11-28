using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class SpawnPointVerification
{
    private const string Armed="HiddenObject.SpawnPointSmoke";
    private static readonly List<string> checks=new();
    private static readonly List<string> errors=new();
    private static double next,deadline;
    private static int stage;
    private static GameManager manager;
    private static LevelData original,testLevel;
    private static ItemData testItem;
    private static Vector3 farScale,farCollider;

    static SpawnPointVerification()
    {
        EditorApplication.update+=Update;
        Application.logMessageReceived+=(message,stack,type)=>
        {
            if(SessionState.GetBool(Armed,false)&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)) errors.Add(message);
        };
    }

    public static void Run()
    {
        Directory.CreateDirectory("TestResults");
        try
        {
            var legacy=JsonUtility.FromJson<SpawnPoint>("{\"x\":0.3,\"y\":0.4}");
            Check(legacy.flag==SpawnPointFlag.far_obj&&legacy.Position==new Vector2(.3f,.4f),"Legacy x/y entries keep coordinates and default to far_obj");
            var levels=Enumerable.Range(1,8).Select(i=>AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Scripts/Data/Level_"+i.ToString("00")+".asset")).ToArray();
            Check(levels.All(level=>level.TryValidate(out _)&&level.spawnPoints.All(point=>point.flag==SpawnPointFlag.far_obj)),"All existing levels validate and all points are far_obj");
            var sample=Object.Instantiate(levels[0]);
            var item=Object.Instantiate(sample.targetItems[0]); item.relativeSize=.15f;
            sample.targetItems=new(){item}; sample.decorationItems.Clear();
            sample.spawnPoints=new(){new(.1f,.5f,SpawnPointFlag.close_obj)};
            Check(!sample.TryValidate(out _),"Enlarged object near edge is rejected");
            sample.spawnPoints=new(){new(.3f,.5f),new(.48f,.5f)};
            Check(sample.TryValidate(out _),"Original far_obj spacing remains valid");
            sample.spawnPoints[0]=new SpawnPoint(.3f,.5f,SpawnPointFlag.close_obj);
            Check(!sample.TryValidate(out _),"Mixed close/far overlap is rejected");
            Object.DestroyImmediate(sample); Object.DestroyImmediate(item);
            File.WriteAllLines("TestResults/SpawnPointData.txt",checks);
            SessionState.SetBool(Armed,true);
            EditorApplication.isPlaying=true;
        }
        catch(Exception e) { Finish(e); }
    }

    private static void Update()
    {
        if(!SessionState.GetBool(Armed,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling) return;
        if(deadline==0) { deadline=EditorApplication.timeSinceStartup+60; next=EditorApplication.timeSinceStartup+.5; }
        if(EditorApplication.timeSinceStartup<next) return;
        next=EditorApplication.timeSinceStartup+.2;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Spawn test timeout");
            if(errors.Count>0) throw new Exception(string.Join("\n",errors));
            switch(stage++)
            {
                case 0:
                    manager=Object.FindFirstObjectByType<GameManager>(); original=manager.Levels[0];
                    testLevel=Object.Instantiate(original); testItem=Object.Instantiate(original.targetItems[0]);
                    testLevel.levelId="spawn-point-test"; testItem.relativeSize=.045f;
                    testLevel.targetItems=new(){testItem}; testLevel.decorationItems.Clear();
                    testLevel.spawnPoints=new(){new(.5f,.5f)};
                    SetLevel(testLevel);
                    Check(manager.StartLevel(0),"Far test level starts");
                    break;
                case 1:
                    var far=manager.SpawnedItems[0];
                    farScale=far.transform.localScale; farCollider=far.GetComponent<Collider2D>().bounds.size;
                    var area=Camera.main.GetComponent<CameraFitter>().VisibleBounds;
                    var bounds=far.GetComponent<SpriteRenderer>().bounds;
                    Check(Mathf.Approximately(Mathf.Max(bounds.size.x,bounds.size.y),Mathf.Min(area.size.x,area.size.y)*testItem.relativeSize),"far_obj preserves previous size");
                    testLevel.spawnPoints[0]=new SpawnPoint(.5f,.5f,SpawnPointFlag.close_obj);
                    manager.Retry();
                    break;
                case 2:
                    var close=manager.SpawnedItems[0];
                    var collider=close.GetComponent<Collider2D>().bounds.size;
                    Check(Mathf.Approximately(close.transform.localScale.x,farScale.x*2)&&Mathf.Approximately(collider.x,farCollider.x*2)&&Mathf.Approximately(collider.y,farCollider.y*2),"close_obj doubles rendering and collider dimensions");
                    var camera=Camera.main; float aspect=camera.aspect;
                    foreach(float ratio in new[]{1f,2.4f})
                    {
                        camera.aspect=ratio; camera.GetComponent<CameraFitter>().Fit();
                        var b=close.GetComponent<SpriteRenderer>().bounds;
                        var min=camera.WorldToViewportPoint(b.min); var max=camera.WorldToViewportPoint(b.max);
                        Check(min.x>=0&&min.y>=0&&max.x<=1&&max.y<=1,"Close object stays visible after resize");
                    }
                    camera.aspect=aspect; camera.GetComponent<CameraFitter>().Fit();
                    manager.ReturnToMenu(); SetLevel(original);
                    Object.Destroy(testLevel); Object.Destroy(testItem);
                    Finish(null);
                    break;
            }
        }
        catch(Exception e) { Finish(e); }
    }

    private static void SetLevel(LevelData level)
    {
        var serialized=new SerializedObject(manager);
        serialized.FindProperty("levels").GetArrayElementAtIndex(0).objectReferenceValue=level;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Check(bool condition,string label)
    {
        if(!condition) throw new Exception("FAILED: "+label);
        checks.Add("PASS: "+label);
    }
    private static void Finish(Exception error)
    {
        SessionState.SetBool(Armed,false);
        File.WriteAllLines("TestResults/SpawnPoints.txt",checks);
        if(error!=null) { File.AppendAllText("TestResults/SpawnPoints.txt",error.ToString()); Debug.LogException(error); }
        else Debug.Log("SPAWN_POINT_VERIFICATION_OK");
        EditorApplication.isPlaying=false;
        if(Application.isBatchMode) EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
    }
}
