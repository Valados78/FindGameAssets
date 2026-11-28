using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CollectionEffectSetup
{
    [MenuItem("Hidden Object/Install soft collection effect")]
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Effects");
        const string materialPath = "Assets/Effects/SoftSparkles.mat";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Effects/SoftSparkle.shader");
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
        material.shader = shader;
        EditorUtility.SetDirty(material);
        var root = new GameObject("SoftCollectSparkles");
        var particles = root.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false; main.playOnAwake = false;
        main.duration = .55f; main.startLifetime = new ParticleSystem.MinMaxCurve(.32f,.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.25f,.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(.18f,.25f);
        main.startColor = new Color(1,.89f,.65f,.65f);
        main.maxParticles = 5; main.gravityModifier = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startRotation = new ParticleSystem.MinMaxCurve(0,Mathf.PI * 2);
        var emission = particles.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0,5) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .12f;
        var color = particles.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1) },
            new[] { new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(0,1) });
        color.color = gradient;
        var size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.65f),new Keyframe(.15f,1),new Keyframe(1,0)));
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV });
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/SoftCollectSparkles.prefab");
        Object.DestroyImmediate(root);
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var manager = Object.FindFirstObjectByType<GameManager>();
        var player = manager.GetComponent<CollectionEffectPlayer>() ?? manager.gameObject.AddComponent<CollectionEffectPlayer>();
        var playerData = new SerializedObject(player);
        playerData.FindProperty("effectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SoftCollectSparkles.prefab");
        playerData.ApplyModifiedPropertiesWithoutUndo();
        var managerData = new SerializedObject(manager);
        managerData.FindProperty("collectEffects").objectReferenceValue = player;
        managerData.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("COLLECTION_EFFECT_SETUP_OK");
    }

    public static void RunAndVerify()
    {
        Run();
        CollectionEffectVerification.Run();
    }
}
