using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private List<LevelData> levels = new();
    [SerializeField] private UIManager uiManager;
    [SerializeField] private SpriteRenderer background;
    [SerializeField] private CameraFitter cameraFitter;
    [SerializeField] private HiddenObjectItem itemPrefab;
    [SerializeField] private Transform itemRoot;
    [SerializeField] private CollectionEffectPlayer collectEffects;
    private readonly List<HiddenObjectItem> spawned = new();
    private readonly List<SpawnPoint> spawnCoordinates = new();
    private readonly HashSet<HiddenObjectItem> registered = new();
    public LevelSession Session { get; } = new();
    public IReadOnlyList<LevelData> Levels => levels;
    public IReadOnlyList<HiddenObjectItem> SpawnedItems => spawned;
    public int CurrentLevelIndex { get; private set; } = -1;
    public GameProgress Progress { get; private set; }

    private void OnEnable()
    {
        if (cameraFitter != null) cameraFitter.ViewChanged += LayoutItems;
    }

    private void OnDisable()
    {
        if (cameraFitter != null) cameraFitter.ViewChanged -= LayoutItems;
    }

    private void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Progress = new GameProgress(GameSavePaths.DirectoryPath);
        uiManager.Initialize(this, levels);
        ReturnToMenu();
    }

    public bool StartLevel(int index)
    {
        if (index < 0 || index >= levels.Count) return false;
        var ids = new HashSet<string>();
        foreach (var entry in levels)
            if (entry == null || string.IsNullOrWhiteSpace(entry.levelId) || !ids.Add(entry.levelId))
            { uiManager.ShowError("У каждого уровня должен быть свой уникальный ID."); return false; }
        if (Progress == null || !Progress.IsUnlocked(index,levels))
        { uiManager.ShowError("Сначала пройдите предыдущие уровни."); return false; }
        var level = levels[index];
        string error = "Отсутствует LevelData.";
        if (level == null || !level.TryValidate(out error))
        { uiManager.ShowError(error); return false; }
        ClearItems();
        CurrentLevelIndex = index;
        background.sprite = level.background;
        background.gameObject.SetActive(true);
        cameraFitter.SetBackground(background);
        Session.Begin(level);
        var points = new List<SpawnPoint>(level.spawnPoints);
        for (int i = points.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (points[i], points[j]) = (points[j], points[i]);
        }
        var items = new List<ItemData>(level.targetItems);
        if (level.decorationItems != null) items.AddRange(level.decorationItems);
        for (int i = 0; i < items.Count; i++)
        {
            var data = items[i];
            bool collectible = i < level.targetItems.Count;
            var item = Instantiate(itemPrefab, itemRoot);
            var renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = data.WorldSprite;
            if (item.TryGetComponent<BoxCollider2D>(out var collider))
            { collider.size = renderer.sprite.bounds.size; collider.offset = renderer.sprite.bounds.center; }
            item.Initialize(this, data, collectible);
            spawned.Add(item);
            spawnCoordinates.Add(points[i]);
            if (collectible) registered.Add(item);
        }
        LayoutItems();
        uiManager.ShowGame(level, Session);
        return true;
    }

    private void LayoutItems()
    {
        if (spawned.Count == 0) return;
        Bounds area = cameraFitter.VisibleBounds;
        float shortSide = Mathf.Min(area.size.x, area.size.y);
        if (shortSide <= 0) return;
        float largest = 0, minimumDistance = float.PositiveInfinity;
        for (int i = 0; i < spawned.Count; i++)
        {
            largest = Mathf.Max(largest, spawned[i].ItemData.relativeSize);
            for (int j = 0; j < i; j++)
            {
                Vector2 delta = spawnCoordinates[i].Position - spawnCoordinates[j].Position;
                minimumDistance = Mathf.Min(minimumDistance, new Vector2(delta.x * area.size.x, delta.y * area.size.y).magnitude);
            }
        }
        // Keep even large items apart when a window becomes narrow.
        float spacingScale = Mathf.Min(1, minimumDistance / (shortSide * largest * Mathf.Sqrt(2) * 1.05f));
        for (int i = 0; i < spawned.Count; i++)
        {
            var item = spawned[i];
            var sprite = item.ItemData.WorldSprite;
            float size = shortSide * item.ItemData.relativeSize * spacingScale * spawnCoordinates[i].SizeMultiplier;
            item.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            var p = spawnCoordinates[i];
            var center = new Vector3(area.min.x + p.x * area.size.x, area.min.y + p.y * area.size.y, background.bounds.center.z);
            item.transform.position = center - item.transform.TransformVector(sprite.bounds.center);
        }
    }

    public bool TryCollect(HiddenObjectItem item)
    {
        if (item == null || !item.CanCollect || !item.isActiveAndEnabled || !registered.Contains(item) || !Session.TryCollect(item.ItemData, item.GetInstanceID())) return false;
        collectEffects?.Play(item.GetComponent<SpriteRenderer>());
        uiManager.MarkFound(item.ItemData, Session.Remaining(item.ItemData));
        uiManager.UpdateProgress(Session);
        if (Session.State == LevelState.Won)
        {
            Progress.Complete(levels[CurrentLevelIndex].levelId);
            uiManager.RefreshProgress();
            uiManager.ShowResult(true);
        }
        return true;
    }

    public void SetDeveloperMode(bool enabled)
    {
        Progress.SetDeveloperMode(enabled);
        uiManager.RefreshProgress();
    }

    public bool ResetProgress()
    {
        bool saved = Progress.Reset();
        uiManager.RefreshProgress();
        return saved;
    }

    private void Update() => Tick(Time.deltaTime);
    public void Tick(float deltaTime)
    {
        if (Session.State != LevelState.Playing) return;
        Session.Tick(deltaTime);
        uiManager.UpdateTimer(Session);
        if (Session.State == LevelState.Lost) uiManager.ShowResult(false);
    }

    public void Retry() { if (CurrentLevelIndex >= 0) StartLevel(CurrentLevelIndex); }
    public void ReturnToMenu()
    {
        Session.ReturnToMenu();
        ClearItems();
        background.gameObject.SetActive(false);
        uiManager.ShowMenu();
    }

    private void ClearItems()
    {
        collectEffects?.Clear();
        foreach (var item in spawned)
            if (item != null) { item.gameObject.SetActive(false); Destroy(item.gameObject); }
        spawned.Clear();
        spawnCoordinates.Clear();
        registered.Clear();
    }
}
