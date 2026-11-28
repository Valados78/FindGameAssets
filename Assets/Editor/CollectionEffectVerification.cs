using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

// Only the collection-effect lifecycle is exercised; no repeated level runs.
[InitializeOnLoad]
public static class CollectionEffectVerification
{
    private const string Armed = "HiddenObject.CollectionEffectSmoke";
    private static readonly List<string> checks = new();
    private static readonly List<string> errors = new();
    private static int stage;
    private static double next, deadline;
    private static GameManager manager;
    private static CollectionEffectPlayer player;
    private static HiddenObjectItem first;
    private static Vector3 position;

    static CollectionEffectVerification()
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
        SessionState.SetBool(Armed,true);
        EditorApplication.isPlaying = true;
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Armed,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (deadline == 0) { deadline = EditorApplication.timeSinceStartup + 60; next = EditorApplication.timeSinceStartup + .5; }
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + .12;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Effect verification timed out");
            if (errors.Count > 0) throw new Exception(string.Join("\n",errors));
            switch(stage++)
            {
                case 0:
                    manager = Object.FindFirstObjectByType<GameManager>();
                    player = manager.GetComponent<CollectionEffectPlayer>();
                    Check(player != null && manager.StartLevel(0),"Effect player configured and level starts");
                    break;
                case 1:
                    first = manager.SpawnedItems[0];
                    position = first.GetComponent<SpriteRenderer>().bounds.center;
                    Click(first,PointerEventData.InputButton.Right);
                    Check(player.GetComponentsInChildren<ParticleSystem>().Length == 0,"Wrong click produces no particles");
                    Click(first,PointerEventData.InputButton.Left);
                    Check(!first.gameObject.activeSelf && manager.Session.FoundCount == 1,"Successful collection hides item and updates count");
                    break;
                case 2:
                    var effects = player.GetComponentsInChildren<ParticleSystem>();
                    Check(effects.Length == 1,"Exactly one independent effect created");
                    var particles = effects[0];
                    Check(Vector3.Distance(particles.transform.position,position) < .001f && particles.gameObject.activeInHierarchy,"Effect survives at collected item's center");
                    Check(!particles.main.loop && particles.main.maxParticles == 5 && particles.particleCount > 0 && particles.particleCount <= 5,"Soft non-looping five-particle burst plays");
                    Check(!ShaderUtil.ShaderHasError(particles.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader),"Sparkle shader compiled successfully");
                    Click(first,PointerEventData.InputButton.Left);
                    Check(!manager.TryCollect(first) && player.GetComponentsInChildren<ParticleSystem>().Length == 1,"Repeat collection cannot create another effect");
                    particles.Simulate(.18f,true,true);
                    GameVerification.Capture("collection-sparkles");
                    next = EditorApplication.timeSinceStartup + 1;
                    break;
                case 3:
                    Check(player.GetComponentsInChildren<ParticleSystem>().Length == 0,"Effect automatically cleaned up");
                    var serialized = new SerializedObject(player);
                    var reference = serialized.FindProperty("effectPrefab");
                    var prefab = reference.objectReferenceValue;
                    reference.objectReferenceValue = null; serialized.ApplyModifiedPropertiesWithoutUndo();
                    Click(manager.SpawnedItems[1],PointerEventData.InputButton.Left);
                    Check(manager.Session.FoundCount == 2 && player.GetComponentsInChildren<ParticleSystem>().Length == 0,"Missing effect prefab does not block collection");
                    reference.objectReferenceValue = prefab; serialized.ApplyModifiedPropertiesWithoutUndo();
                    Click(manager.SpawnedItems[2],PointerEventData.InputButton.Left);
                    manager.Retry();
                    Check(player.GetComponentsInChildren<ParticleSystem>().Length == 0,"Restart clears active effects");
                    Finish(null);
                    break;
            }
        }
        catch (Exception e) { Finish(e); }
    }

    private static void Click(HiddenObjectItem item, PointerEventData.InputButton button) =>
        ExecuteEvents.Execute(item.gameObject,new PointerEventData(EventSystem.current) { button = button },ExecuteEvents.pointerClickHandler);

    private static void Check(bool condition,string label)
    {
        if (!condition) throw new Exception("FAILED: " + label);
        checks.Add("PASS: " + label);
    }

    private static void Finish(Exception error)
    {
        SessionState.SetBool(Armed,false);
        File.WriteAllLines("TestResults/CollectionEffects.txt",checks);
        if (error != null) { File.AppendAllText("TestResults/CollectionEffects.txt",error.ToString()); Debug.LogException(error); }
        else Debug.Log("COLLECTION_EFFECT_VERIFICATION_OK");
        EditorApplication.isPlaying = false;
        if (Application.isBatchMode) EditorApplication.delayCall += () => EditorApplication.Exit(error == null ? 0 : 1);
    }
}
