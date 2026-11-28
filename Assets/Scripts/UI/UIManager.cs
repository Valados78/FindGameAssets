using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField] private GameObject menuPanel, gamePanel, resultPanel;
    [SerializeField] private Transform levelButtonRoot, targetRoot;
    [SerializeField] private Button levelButtonPrefab;
    [SerializeField] private TargetRow targetRowPrefab;
    [SerializeField] private ScrollRect targetScroll;
    [SerializeField] private Text timerText, progressText, levelTitle, resultTitle, menuMessage;
    [SerializeField] private Button retryButton, menuButton, resultRetryButton, resultMenuButton;
    [SerializeField] private GameObject levelSelectPanel, settingsPanel;
    [SerializeField] private Button playButton, settingsButton, quitButton, levelsBackButton, settingsBackButton;
    [SerializeField] private Toggle developerModeToggle;
    [SerializeField] private Button resetProgressButton, confirmResetButton, cancelResetButton;
    [SerializeField] private GameObject resetConfirmPanel;
    [SerializeField] private Text settingsStatus, resetMessage, resultSaveStatus;
    private GameManager manager;
    private IReadOnlyList<LevelData> levels;
    private readonly List<Button> levelButtons = new();
    private readonly Dictionary<ItemData, TargetRow> rows = new();
    private int lastSecond = int.MinValue;
    private int layoutWidth = -1, layoutHeight = -1;
    private float layoutScale = -1;
    private Canvas rootCanvas;
    public const float SidebarWidth = 160;

    public void Initialize(GameManager manager, IReadOnlyList<LevelData> levels)
    {
        this.manager = manager; this.levels = levels;
        ApplyInterfaceLayout();
        developerModeToggle.onValueChanged.AddListener(manager.SetDeveloperMode);
        resetProgressButton.onClick.AddListener(ShowResetConfirmation);
        cancelResetButton.onClick.AddListener(() => resetConfirmPanel.SetActive(false));
        confirmResetButton.onClick.AddListener(() =>
        {
            if (manager.ResetProgress()) resetConfirmPanel.SetActive(false);
            else resetMessage.text = manager.Progress.LastError;
        });
        playButton.onClick.AddListener(ShowLevelSelection);
        settingsButton.onClick.AddListener(ShowSettings);
        quitButton.onClick.AddListener(QuitGame);
        levelsBackButton.onClick.AddListener(ShowMenu);
        settingsBackButton.onClick.AddListener(ShowMenu);
        retryButton.onClick.AddListener(manager.Retry);
        menuButton.onClick.AddListener(manager.ReturnToMenu);
        resultRetryButton.onClick.AddListener(manager.Retry);
        resultMenuButton.onClick.AddListener(manager.ReturnToMenu);
        for (int i = 0; i < levels.Count; i++)
        {
            int index = i;
            var button = Instantiate(levelButtonPrefab, levelButtonRoot);
            var level = levels[i];
            button.name = "LevelButton_" + i;
            button.GetComponent<LayoutElement>().preferredHeight = 52;
            button.GetComponentInChildren<Text>().text = level != null ? level.displayName : "Уровень не настроен";
            button.interactable = level != null;
            button.onClick.AddListener(() => manager.StartLevel(index));
            levelButtons.Add(button);
        }
        RefreshProgress();
    }

    public void ApplyInterfaceLayout()
    {
        ConfigureCompactLayout();
        ConfigureNavigationScreens();
        ConfigureProgressSettings();
    }

    private void ConfigureProgressSettings()
    {
        levelButtonRoot.GetComponent<VerticalLayoutGroup>().spacing = 10;
        if (developerModeToggle != null) return;
        MakeText("SettingsTitle",settingsPanel.transform,"НАСТРОЙКИ",new Vector2(.25f,.82f),new Vector2(.75f,.95f),30);
        var row = MakeRect("DeveloperModeToggle",settingsPanel.transform,new Vector2(.3f,.63f),new Vector2(.7f,.73f));
        row.gameObject.AddComponent<Image>().color = new Color(.19f,.35f,.36f);
        developerModeToggle = row.gameObject.AddComponent<Toggle>();
        var box = MakeRect("Box",row,new Vector2(.025f,.25f),new Vector2(.12f,.75f));
        var boxImage = box.gameObject.AddComponent<Image>(); boxImage.color = new Color(.08f,.17f,.18f);
        var mark = MakeRect("Checkmark",box,new Vector2(.2f,.2f),new Vector2(.8f,.8f)).gameObject.AddComponent<Image>();
        mark.color = new Color(.91f,.77f,.43f);
        developerModeToggle.targetGraphic = boxImage;
        developerModeToggle.graphic = mark;
        MakeText("Label",row,"Режим разработчика",new Vector2(.16f,0),new Vector2(.98f,1),24);
        MakeText("DeveloperHint",settingsPanel.transform,"Открывает все уровни без прохождения предыдущих.",new Vector2(.22f,.51f),new Vector2(.78f,.6f),20);
        resetProgressButton = MakeButton("ResetProgressButton",settingsPanel.transform,"Сбросить прогресс",new Vector2(.3f,.33f),new Vector2(.7f,.42f));
        MakeText("SettingsStatus",settingsPanel.transform,"",new Vector2(.15f,.13f),new Vector2(.85f,.27f),19);
        settingsStatus = settingsPanel.transform.Find("SettingsStatus").GetComponent<Text>();
        MakeText("SaveStatus",resultPanel.transform,"",new Vector2(.15f,.5f),new Vector2(.85f,.59f),18);
        resultSaveStatus = resultPanel.transform.Find("SaveStatus").GetComponent<Text>();
        resetConfirmPanel = MakePanel("ResetProgressConfirmation",new Color(.025f,.08f,.09f,.98f));
        MakeText("Message",resetConfirmPanel.transform,"",new Vector2(.2f,.55f),new Vector2(.8f,.78f),25);
        resetMessage = resetConfirmPanel.transform.Find("Message").GetComponent<Text>();
        confirmResetButton = MakeButton("ConfirmResetButton",resetConfirmPanel.transform,"Сбросить",new Vector2(.26f,.35f),new Vector2(.48f,.45f));
        cancelResetButton = MakeButton("CancelResetButton",resetConfirmPanel.transform,"Отмена",new Vector2(.52f,.35f),new Vector2(.74f,.45f));
        resetConfirmPanel.SetActive(false);
    }

    private void ShowResetConfirmation()
    {
        resetMessage.text = "Сбросить прохождение всех уровней?\nРежим разработчика тоже будет выключен.";
        resetConfirmPanel.SetActive(true);
    }

    public void RefreshProgress()
    {
        if (manager?.Progress == null || levels == null) return;
        int completed = 0;
        for (int i = 0; i < levels.Count; i++)
        {
            var level = levels[i];
            bool unlocked = manager.Progress.IsUnlocked(i,levels);
            bool done = level != null && manager.Progress.IsCompleted(level.levelId);
            if (done) completed++;
            if (i >= levelButtons.Count) continue;
            levelButtons[i].interactable = unlocked;
            levelButtons[i].GetComponentInChildren<Text>(true).text = (i+1) + ". " + (level != null ? level.displayName : "Уровень не настроен") +
                (done ? "  ✓" : unlocked ? "" : "  · закрыт");
        }
        developerModeToggle.SetIsOnWithoutNotify(manager.Progress.DeveloperMode);
        settingsStatus.text = manager.Progress.LastError ?? ("Пройдено: " + completed + " из " + levels.Count);
    }

    private void ConfigureCompactLayout()
    {
        // Also supports scenes created before the compact list was introduced.
        var side = levelTitle.transform.parent as RectTransform;
        rootCanvas = GetComponent<Canvas>();
        Place(side, Vector2.zero, new Vector2(0, 1));
        side.offsetMax = new Vector2(SidebarWidth, 0);
        Place(levelTitle.rectTransform, new Vector2(.08f, .91f), new Vector2(.92f, .98f));
        levelTitle.fontStyle = FontStyle.Bold;
        levelTitle.resizeTextMaxSize = levelTitle.fontSize = 20;
        Place(progressText.rectTransform, new Vector2(.08f, .84f), new Vector2(.92f, .9f));
        Place(timerText.rectTransform, new Vector2(.08f, .78f), new Vector2(.92f, .83f));
        var instructions = side.Find("Instructions");
        if (instructions != null) instructions.gameObject.SetActive(false);
        retryButton.GetComponentInChildren<Text>(true).text = "Заново";
        menuButton.GetComponentInChildren<Text>(true).text = "Меню";
        retryButton.GetComponentInChildren<Text>(true).resizeTextMaxSize = 18;
        menuButton.GetComponentInChildren<Text>(true).resizeTextMaxSize = 18;
        Place((RectTransform)retryButton.transform, new Vector2(.08f, .1f), new Vector2(.92f, .16f));
        Place((RectTransform)menuButton.transform, new Vector2(.08f, .025f), new Vector2(.92f, .085f));
        UpdateCameraViewport();
        if (targetScroll == null)
        {
            var viewport = (RectTransform)targetRoot;
            var previousLayout = viewport.GetComponent<VerticalLayoutGroup>();
            if (previousLayout != null)
            {
                previousLayout.enabled = false;
                if (Application.isPlaying) Destroy(previousLayout); else DestroyImmediate(previousLayout);
            }
            var image = viewport.GetComponent<Image>() ?? viewport.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            if (viewport.GetComponent<RectMask2D>() == null) viewport.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.gameObject.layer = viewport.gameObject.layer;
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            targetScroll = viewport.gameObject.AddComponent<ScrollRect>();
            targetScroll.viewport = viewport;
            targetScroll.content = content;
            targetScroll.horizontal = false;
            targetScroll.vertical = true;
            targetScroll.movementType = ScrollRect.MovementType.Clamped;
            targetScroll.scrollSensitivity = 30;
            targetRoot = content;
        }
        Place(targetScroll.viewport, new Vector2(.08f, .19f), new Vector2(.92f, .83f));
    }

    private void Update()
    {
        if (layoutWidth != Screen.width || layoutHeight != Screen.height || (rootCanvas != null && layoutScale != rootCanvas.scaleFactor)) UpdateCameraViewport();
    }

    private void UpdateCameraViewport()
    {
        layoutWidth = Screen.width; layoutHeight = Screen.height;
        var canvas = GetComponent<Canvas>();
        if (Camera.main == null || canvas == null || Screen.width <= 0) return;
        layoutScale = canvas.scaleFactor;
        float left = Mathf.Clamp(SidebarWidth * canvas.scaleFactor / Screen.width, 0, .8f);
        Camera.main.rect = new Rect(left, 0, 1 - left, 1);
        var fitter = Camera.main.GetComponent<CameraFitter>();
        if (fitter != null) fitter.Fit();
    }

    private void ConfigureNavigationScreens()
    {
        if (levelSelectPanel != null && settingsPanel != null) return;
        var background = menuPanel.GetComponent<Image>().color;
        levelSelectPanel = MakePanel("LevelSelection", background);
        settingsPanel = MakePanel("Settings", background);
        levelsBackButton = MakeButton("LevelsBackButton", levelSelectPanel.transform, "← Назад", new Vector2(.025f,.9f), new Vector2(.18f,.97f));
        settingsBackButton = MakeButton("SettingsBackButton", settingsPanel.transform, "← Назад", new Vector2(.025f,.9f), new Vector2(.18f,.97f));
        MakeText("LevelSelectionTitle", levelSelectPanel.transform, "ВЫБОР УРОВНЯ", new Vector2(.25f,.84f), new Vector2(.75f,.96f), 30);
        var viewport = MakeRect("LevelViewport", levelSelectPanel.transform, new Vector2(.25f,.14f), new Vector2(.75f,.79f));
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        levelButtonRoot.SetParent(viewport, false);
        var content = (RectTransform)levelButtonRoot;
        content.anchorMin = new Vector2(0,1); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f,1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        var size = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
        size.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
        menuMessage.transform.SetParent(levelSelectPanel.transform, false);
        Place(menuMessage.rectTransform, new Vector2(.2f,.025f), new Vector2(.8f,.12f));
        menuMessage.text = "";
        foreach (string name in new[] { "Subtitle", "Note" })
        {
            var text = menuPanel.transform.Find(name);
            if (text != null) text.gameObject.SetActive(false);
        }
        var actions = MakeRect("MainMenuActions", menuPanel.transform, new Vector2(.31f,.24f), new Vector2(.69f,.65f));
        var layout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 18; layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        playButton = MakeButton("PlayButton", actions, "Уровни", Vector2.zero, Vector2.one);
        settingsButton = MakeButton("SettingsButton", actions, "Настройки", Vector2.zero, Vector2.one);
        quitButton = MakeButton("QuitButton", actions, "Выход", Vector2.zero, Vector2.one);
        levelSelectPanel.SetActive(false); settingsPanel.SetActive(false);
    }

    private RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = 5; rect.SetParent(parent, false); Place(rect, min, max); return rect;
    }

    private GameObject MakePanel(string name, Color color)
    {
        var rect = MakeRect(name, transform, Vector2.zero, Vector2.one);
        rect.gameObject.AddComponent<Image>().color = color; return rect.gameObject;
    }

    private Button MakeButton(string name, Transform parent, string text, Vector2 min, Vector2 max)
    {
        var button = Instantiate(levelButtonPrefab, parent);
        button.name = name;
        Place((RectTransform)button.transform, min, max);
        button.GetComponentInChildren<Text>(true).text = text;
        return button;
    }

    private void MakeText(string name, Transform parent, string text, Vector2 min, Vector2 max, int fontSize)
    {
        var label = MakeRect(name, parent, min, max).gameObject.AddComponent<Text>();
        label.font = levelTitle.font; label.fontSize = fontSize; label.color = levelTitle.color;
        label.alignment = TextAnchor.MiddleCenter; label.text = text; label.raycastTarget = false;
    }

    public void ShowLevelSelection()
    {
        resetConfirmPanel.SetActive(false);
        RefreshProgress();
        menuPanel.SetActive(false); settingsPanel.SetActive(false); levelSelectPanel.SetActive(true);
        menuMessage.text = "";
    }

    public void ShowSettings()
    {
        resetConfirmPanel.SetActive(false);
        RefreshProgress();
        menuPanel.SetActive(false); levelSelectPanel.SetActive(false); settingsPanel.SetActive(true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public void ShowMenu()
    {
        resetConfirmPanel.SetActive(false);
        menuPanel.SetActive(true);
        gamePanel.SetActive(false);
        resultPanel.SetActive(false);
        levelSelectPanel.SetActive(false);
        settingsPanel.SetActive(false);
        menuMessage.text = "";
    }

    public void ShowGame(LevelData level, LevelSession session)
    {
        resetConfirmPanel.SetActive(false);
        menuPanel.SetActive(false);
        levelSelectPanel.SetActive(false);
        settingsPanel.SetActive(false);
        resultPanel.SetActive(false);
        gamePanel.SetActive(true);
        levelTitle.text = "НАЙТИ";
        foreach (Transform child in targetRoot)
        { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        rows.Clear();
        foreach (var item in level.targetItems)
        {
            if (rows.ContainsKey(item)) continue;
            var row = Instantiate(targetRowPrefab, targetRoot);
            row.Initialize(item, session.Remaining(item), level.targetDisplayMode);
            rows.Add(item, row);
        }
        lastSecond = int.MinValue;
        UpdateTimer(session);
        UpdateProgress(session);
        if (targetScroll != null)
        {
            var top = targetScroll.viewport.anchorMax;
            top.y = session.HasTimeLimit ? .77f : .83f;
            targetScroll.viewport.anchorMax = top;
            Canvas.ForceUpdateCanvases();
            targetScroll.StopMovement();
            targetScroll.verticalNormalizedPosition = 1;
        }
    }

    public void MarkFound(ItemData item, int remaining)
    { if (rows.TryGetValue(item, out var row)) row.SetRemaining(remaining); }
    public void UpdateProgress(LevelSession session) => progressText.text = session.FoundCount + " / " + session.TotalCount;

    public void UpdateTimer(LevelSession session)
    {
        int seconds = session.HasTimeLimit ? Mathf.CeilToInt(session.TimeRemaining) : -1;
        if (seconds == lastSecond) return;
        lastSecond = seconds;
        timerText.gameObject.SetActive(session.HasTimeLimit);
        timerText.text = seconds < 0 ? "" : (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    public void ShowResult(bool won)
    {
        resultSaveStatus.text = manager?.Progress?.LastError ?? "";
        resultTitle.text = won ? "Все предметы найдены!" : "Время вышло";
        resultPanel.SetActive(true);
    }

    public void ShowError(string error) { menuMessage.text = error; }
}
