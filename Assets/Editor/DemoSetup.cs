using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Генератор заготовки. Запускается явно, никогда при обычном открытии проекта.
public static class DemoSetup
{
    private static readonly Color Ink = new(0.075f, 0.16f, 0.18f);
    private static readonly Color Paper = new(0.96f, 0.92f, 0.8f);
    private static Font font;

    [MenuItem("Hidden Object/Rebuild demo scene (overwrites SampleScene)")]
    public static void Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory("Assets/Art/Items");
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var apple = MakeItem("Apple", "apple", "Яблоко", "Красное, круглое, растёт на дереве.", 0);
        var key = MakeItem("Key", "key", "Ключ", "Открывает замок.", 1);
        var star = MakeItem("Star", "star", "Звезда", "У неё пять лучей.", 2);
        const string bgPath = "Assets/Art/Background/beautiful-office-space-cartoon-style.jpg";
        var bgImporter = (TextureImporter)AssetImporter.GetAtPath(bgPath);
        bgImporter.maxTextureSize = 2048;
        bgImporter.mipmapEnabled = false;
        bgImporter.isReadable = false;
        bgImporter.textureCompression = TextureImporterCompression.Compressed;
        bgImporter.SaveAndReimport();
        var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);
        var points = new List<Vector2> { new(.12f,.34f), new(.30f,.44f), new(.50f,.43f), new(.73f,.36f), new(.9f,.45f), new(.36f,.19f), new(.59f,.18f), new(.83f,.12f) };
        var level1 = Asset<LevelData>("Assets/Scripts/Data/Level_01.asset");
        level1.displayName = "Офис · спокойный поиск";
        level1.background = bgSprite;
        level1.timeLimit = 0;
        level1.targetItems = new() { apple, key, star };
        // Random offsets on an evenly spaced grid preserve safe distances.
        level1.spawnPoints = new List<Vector2>
        {
            new(0.6911f, 0.8802f),
            new(0.5010f, 0.6979f),
            new(0.6916f, 0.1143f),
            new(0.3175f, 0.3173f),
            new(0.1239f, 0.5079f),
            new(0.6959f, 0.3131f),
            new(0.3151f, 0.6834f),
            new(0.1150f, 0.8855f),
            new(0.3163f, 0.5009f),
            new(0.5038f, 0.4971f),
            new(0.8879f, 0.5002f),
            new(0.6844f, 0.5059f),
            new(0.1142f, 0.3166f),
            new(0.8817f, 0.3155f),
            new(0.8722f, 0.1131f),
            new(0.1187f, 0.6875f),
            new(0.8755f, 0.6979f),
            new(0.3076f, 0.8721f),
            new(0.8759f, 0.8857f),
            new(0.4931f, 0.8811f),
            new(0.3173f, 0.1224f),
            new(0.6831f, 0.6839f),
            new(0.4959f, 0.3108f),
            new(0.5072f, 0.1121f),
            new(0.1175f, 0.1226f),
        };
        EditorUtility.SetDirty(level1);
        var level2 = Asset<LevelData>("Assets/Scripts/Data/Level_02.asset");
        level2.displayName = "Офис · на время";
        level2.background = bgSprite;
        level2.timeLimit = 90;
        level2.targetItems = new() { apple, key, star, apple, key, star };
        level2.spawnPoints = new(points);
        EditorUtility.SetDirty(level2);

        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) throw new InvalidOperationException("Sprite Unlit shader is missing.");
        const string matPath = "Assets/Art/Items/ItemUnlit.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, matPath); }
        material.shader = shader;
        EditorUtility.SetDirty(material);
        var itemObject = new GameObject("ItemPrefab", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(HiddenObjectItem));
        itemObject.layer = 6;
        itemObject.GetComponent<SpriteRenderer>().sprite = apple.WorldSprite;
        itemObject.GetComponent<SpriteRenderer>().sharedMaterial = material;
        itemObject.GetComponent<SpriteRenderer>().sortingOrder = 10;
        Set(itemObject.GetComponent<HiddenObjectItem>(), "itemData", apple);
        var itemPrefab = PrefabUtility.SaveAsPrefabAsset(itemObject, "Assets/Prefabs/ItemPrefab.prefab").GetComponent<HiddenObjectItem>();
        UnityEngine.Object.DestroyImmediate(itemObject);
        var rowObject = Rect("TargetIconPrefab", null).gameObject;
        var row = rowObject.AddComponent<TargetRow>();
        var icon = Image("Icon", rowObject.transform, Color.white);
        Place(icon.rectTransform, new(.04f,.16f), new(.24f,.84f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var label = Label("Label", rowObject.transform, "Предмет", 22);
        Place(label.rectTransform, new(.3f,0), new(1,1));
        Set(row, "icon", icon); Set(row, "label", label);
        var rowPrefab = PrefabUtility.SaveAsPrefabAsset(rowObject, "Assets/Prefabs/TargetIconPrefab.prefab").GetComponent<TargetRow>();
        UnityEngine.Object.DestroyImmediate(rowObject);
        var buttonObject = Button("LevelButtonPrefab", null, "Уровень").gameObject;
        var buttonPrefab = PrefabUtility.SaveAsPrefabAsset(buttonObject, "Assets/Prefabs/LevelButton.prefab").GetComponent<Button>();
        UnityEngine.Object.DestroyImmediate(buttonObject);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(CameraFitter), typeof(Physics2DRaycaster));
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(0,0,-10);
        var camera = cam.GetComponent<Camera>();
        camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Ink;
        camera.rect = new Rect(.27f, 0, .73f, 1);
        camera.allowHDR = false; camera.allowMSAA = false;
        cam.GetComponent<Physics2DRaycaster>().eventMask = 1 << 6;
        var bg = new GameObject("Background", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        bg.sprite = bgSprite; bg.sharedMaterial = material;
        var itemRoot = new GameObject("Spawned items").transform;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = 5;
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,800);
        scaler.matchWidthOrHeight = .5f;
        var ui = canvasObject.AddComponent<UIManager>();
        var game = Rect("GameHUD", canvasObject.transform); Place(game, Vector2.zero, Vector2.one);
        var side = Image("Sidebar", game, Ink); Place(side.rectTransform, Vector2.zero, new(.27f,1));
        var title = Label("LevelTitle", side.transform, "Локация", 26); Place(title.rectTransform, new(.08f,.84f), new(.92f,.97f));
        var timer = Label("Timer", side.transform, "Время", 22); Place(timer.rectTransform, new(.08f,.75f), new(.92f,.83f));
        var progress = Label("Progress", side.transform, "Найдено", 22); Place(progress.rectTransform, new(.08f,.67f), new(.92f,.74f));
        var targets = Rect("Targets", side.transform); Place(targets, new(.06f,.3f), new(.94f,.65f));
        var targetLayout = targets.gameObject.AddComponent<VerticalLayoutGroup>();
        targetLayout.spacing = 8; targetLayout.childControlWidth = true; targetLayout.childControlHeight = true;
        targetLayout.childForceExpandWidth = true; targetLayout.childForceExpandHeight = false;
        // Предпочтительная высота задаётся на самом префабе ниже.
        var rowAsset = PrefabUtility.LoadPrefabContents("Assets/Prefabs/TargetIconPrefab.prefab");
        rowAsset.AddComponent<LayoutElement>().preferredHeight = 66;
        PrefabUtility.SaveAsPrefabAsset(rowAsset, "Assets/Prefabs/TargetIconPrefab.prefab");
        PrefabUtility.UnloadPrefabContents(rowAsset);
        rowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TargetIconPrefab.prefab").GetComponent<TargetRow>();
        var instructions = Label("Instructions", side.transform, "Нажимайте левой кнопкой мыши на предметы в локации.", 18);
        Place(instructions.rectTransform, new(.08f,.19f), new(.92f,.29f));
        var retry = Button("RetryButton", side.transform, "Начать заново"); Place(retry.GetComponent<RectTransform>(), new(.08f,.1f), new(.92f,.17f));
        var menuButton = Button("MenuButton", side.transform, "В главное меню"); Place(menuButton.GetComponent<RectTransform>(), new(.08f,.02f), new(.92f,.09f));

        var menu = Image("MainMenu", canvasObject.transform, Ink); Place(menu.rectTransform, Vector2.zero, Vector2.one);
        var menuTitle = Label("Title", menu.transform, "БЮРО НАХОДОК", 50, TextAnchor.MiddleCenter); Place(menuTitle.rectTransform, new(.15f,.74f), new(.85f,.9f));
        var subtitle = Label("Subtitle", menu.transform, "Маленькие вещи. Внимательный взгляд.", 24, TextAnchor.MiddleCenter); Place(subtitle.rectTransform, new(.15f,.65f), new(.85f,.73f));
        var message = Label("Message", menu.transform, "", 22, TextAnchor.MiddleCenter); Place(message.rectTransform, new(.15f,.53f), new(.85f,.64f));
        var buttons = Rect("LevelButtons", menu.transform); Place(buttons, new(.25f,.25f), new(.75f,.5f));
        var layout = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 18; layout.childControlHeight = true; layout.childControlWidth = true;
        layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
        var note = Label("Note", menu.transform, "Два режима одной локации · новая расстановка при каждом запуске", 18, TextAnchor.MiddleCenter); Place(note.rectTransform, new(.12f,.08f), new(.88f,.2f));

        var result = Image("ResultOverlay", canvasObject.transform, new Color(.02f,.06f,.07f,.9f)); Place(result.rectTransform, Vector2.zero, Vector2.one);
        var resultTitle = Label("ResultTitle", result.transform, "Результат", 40, TextAnchor.MiddleCenter); Place(resultTitle.rectTransform, new(.15f,.59f), new(.85f,.77f));
        var resultRetry = Button("ResultRetryButton", result.transform, "Попробовать ещё раз"); Place(resultRetry.GetComponent<RectTransform>(), new(.32f,.4f), new(.68f,.49f));
        var resultMenu = Button("ResultMenuButton", result.transform, "В главное меню"); Place(resultMenu.GetComponent<RectTransform>(), new(.32f,.28f), new(.68f,.37f));
        Set(ui,"menuPanel",menu.gameObject); Set(ui,"gamePanel",game.gameObject); Set(ui,"resultPanel",result.gameObject);
        Set(ui,"levelButtonRoot",buttons); Set(ui,"targetRoot",targets); Set(ui,"levelButtonPrefab",buttonPrefab); Set(ui,"targetRowPrefab",rowPrefab);
        Set(ui,"timerText",timer); Set(ui,"progressText",progress); Set(ui,"levelTitle",title); Set(ui,"resultTitle",resultTitle); Set(ui,"menuMessage",message);
        Set(ui,"retryButton",retry); Set(ui,"menuButton",menuButton); Set(ui,"resultRetryButton",resultRetry); Set(ui,"resultMenuButton",resultMenu);
        var manager = new GameObject("GameManager").AddComponent<GameManager>();
        Set(manager,"uiManager",ui); Set(manager,"background",bg); Set(manager,"cameraFitter",cam.GetComponent<CameraFitter>());
        Set(manager,"itemPrefab",AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ItemPrefab.prefab").GetComponent<HiddenObjectItem>()); Set(manager,"itemRoot",itemRoot);
        var serialized = new SerializedObject(manager);
        var levels = serialized.FindProperty("levels"); levels.arraySize = 2;
        levels.GetArrayElementAtIndex(0).objectReferenceValue = level1;
        levels.GetArrayElementAtIndex(1).objectReferenceValue = level2;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Set(cam.GetComponent<CameraFitter>(),"background",bg);
        cam.GetComponent<CameraFitter>().Fit();
        game.gameObject.SetActive(false); result.gameObject.SetActive(false); bg.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/SampleScene.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true) };
        PlayerSettings.productName = "Бюро находок";
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = true;
        QualitySettings.vSyncCount = 0;
        var pipeline = new SerializedObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Settings/UniversalRP.asset"));
        pipeline.FindProperty("m_SupportsHDR").boolValue = false;
        pipeline.FindProperty("m_MainLightShadowsSupported").boolValue = false;
        pipeline.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
        pipeline.ApplyModifiedPropertiesWithoutUndo();
        // Фон не должен попадать в атлас мелких предметов.
        const string atlasPath = "Assets/GameAtlas.spriteatlasv2";
        string atlasText = File.ReadAllText(atlasPath);
        atlasText = atlasText.Replace(AssetDatabase.AssetPathToGUID("Assets/Art"), AssetDatabase.AssetPathToGUID("Assets/Art/Items"));
        File.WriteAllText(atlasPath, atlasText);
        string atlasMeta = File.ReadAllText(atlasPath + ".meta")
            .Replace("enableRotation: 1", "enableRotation: 0")
            .Replace("enableTightPacking: 1", "enableTightPacking: 0")
            .Replace("enableAlphaDilation: 0", "enableAlphaDilation: 1")
            .Replace("textureCompression: 0", "textureCompression: 1");
        File.WriteAllText(atlasPath + ".meta", atlasMeta);
        AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();
        Debug.Log("DEMO_SETUP_OK: scene, two levels, UI and prefabs saved.");
    }

    private static T Asset<T>(string path) where T : ScriptableObject
    {
        var value = AssetDatabase.LoadAssetAtPath<T>(path);
        if (value != null) return value;
        value = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(value,path); return value;
    }

    private static ItemData MakeItem(string assetName, string id, string title, string clue, int shape)
    {
        string path = "Assets/Art/Items/" + id + ".png";
        var texture = new Texture2D(128,128,TextureFormat.RGBA32,false);
        var colors = new Color[128*128];
        var star = new Vector2[10];
        for (int i=0;i<10;i++) { float a = (90 + i * 36) * Mathf.Deg2Rad; star[i] = new Vector2(.5f,.5f) + new Vector2(Mathf.Cos(a),Mathf.Sin(a)) * (i%2==0 ? .43f : .19f); }
        for (int y=0;y<128;y++) for (int x=0;x<128;x++)
        {
            var p = new Vector2((x+.5f)/128,(y+.5f)/128);
            Color color = Color.clear;
            if (shape == 0)
            {
                if (Vector2.Distance(p,new Vector2(.36f,.45f)) < .26f || Vector2.Distance(p,new Vector2(.64f,.45f)) < .26f)
                    color = new Color(.73f + .18f*p.y,.12f,.08f);
                if (p.x>.47f && p.x<.54f && p.y>.65f && p.y<.9f) color = new Color(.3f,.17f,.08f);
                if (Mathf.Pow((p.x-.65f)/.18f,2) + Mathf.Pow((p.y-.8f)/.08f,2)<1) color = new Color(.25f,.53f,.18f);
                if (Mathf.Pow((p.x-.27f)/.045f,2)+Mathf.Pow((p.y-.53f)/.1f,2)<1) color = new Color(1,.55f,.38f);
            }
            else if (shape == 1)
            {
                float d = Vector2.Distance(p,new Vector2(.3f,.68f));
                bool ring = d < .23f && d > .12f;
                bool stem = p.x>.27f && p.x<.37f && p.y>.13f && p.y<.52f;
                bool tooth = p.x>.33f && p.x<.57f && ((p.y>.13f && p.y<.22f) || (p.y>.29f && p.y<.38f));
                if (ring || stem || tooth) color = new Color(.89f,.63f+.15f*p.y,.18f);
            }
            else if (Inside(p,star)) color = new Color(1,.65f+.2f*p.y,.14f);
            colors[y*128+x] = color;
        }
        texture.SetPixels(colors); texture.Apply(); File.WriteAllBytes(path,texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128; importer.mipmapEnabled = false; importer.isReadable = false;
        importer.alphaIsTransparency = true; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 128;
        importer.SaveAndReimport();
        var item = Asset<ItemData>("Assets/Scripts/Data/"+assetName+".asset");
        item.itemId=id; item.displayName=title; item.clue=clue;
        item.uiIcon=item.worldSprite=AssetDatabase.LoadAssetAtPath<Sprite>(path); item.relativeSize=.045f;
        EditorUtility.SetDirty(item); return item;
    }

    private static bool Inside(Vector2 p, Vector2[] vertices)
    {
        bool inside=false;
        for(int i=0,j=vertices.Length-1;i<vertices.Length;j=i++)
            if ((vertices[i].y>p.y)!=(vertices[j].y>p.y) && p.x<(vertices[j].x-vertices[i].x)*(p.y-vertices[i].y)/(vertices[j].y-vertices[i].y)+vertices[i].x) inside=!inside;
        return inside;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var value = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        value.gameObject.layer=5; value.SetParent(parent,false); return value;
    }
    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=Vector2.zero; rect.offsetMax=Vector2.zero; rect.localScale=Vector3.one; }
    private static Image Image(string name, Transform parent, Color color)
    { var value=Rect(name,parent).gameObject.AddComponent<Image>(); value.color=color; return value; }
    private static Text Label(string name, Transform parent, string text, int size, TextAnchor alignment=TextAnchor.MiddleLeft)
    {
        var value=Rect(name,parent).gameObject.AddComponent<Text>();
        value.font=font; value.text=text; value.fontSize=size; value.color=Paper; value.alignment=alignment;
        value.raycastTarget=false; value.horizontalOverflow=HorizontalWrapMode.Wrap; value.verticalOverflow=VerticalWrapMode.Truncate;
        value.resizeTextForBestFit=true; value.resizeTextMinSize=Mathf.Min(16,size); value.resizeTextMaxSize=size;
        return value;
    }
    private static Button Button(string name, Transform parent, string text)
    {
        var image=Image(name,parent,new Color(.19f,.35f,.36f));
        var button=image.gameObject.AddComponent<Button>();
        button.targetGraphic=image;
        var colors=button.colors; colors.highlightedColor=new Color(1,.86f,.6f); colors.pressedColor=new Color(.65f,.77f,.72f); button.colors=colors;
        var label=Label("Label",image.transform,text,24,TextAnchor.MiddleCenter); Place(label.rectTransform,new(.04f,.04f),new(.96f,.96f));
        image.gameObject.AddComponent<LayoutElement>().preferredHeight=68;
        return button;
    }
    private static void Set(UnityEngine.Object target,string name,UnityEngine.Object value)
    {
        var serialized=new SerializedObject(target); serialized.FindProperty(name).objectReferenceValue=value; serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
