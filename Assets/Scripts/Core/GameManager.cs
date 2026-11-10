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
    private readonly List<HiddenObjectItem> spawned = new();
    private readonly HashSet<HiddenObjectItem> registered = new();
    public LevelSession Session { get; } = new();
    public IReadOnlyList<LevelData> Levels => levels;
    public IReadOnlyList<HiddenObjectItem> SpawnedItems => spawned;
    public int CurrentLevelIndex { get; private set; } = -1;

    private void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        uiManager.Initialize(this, levels);
        ReturnToMenu();
    }

    public bool StartLevel(int index)
    {
        if (index < 0 || index >= levels.Count) return false;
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
        var points = new List<Vector2>(level.spawnPoints);
        for (int i = points.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (points[i], points[j]) = (points[j], points[i]);
        }
        Bounds bounds = background.bounds;
        for (int i = 0; i < level.targetItems.Count; i++)
        {
            var data = level.targetItems[i];
            var item = Instantiate(itemPrefab, itemRoot);
            var renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = data.WorldSprite;
            float size = Mathf.Min(bounds.size.x, bounds.size.y) * data.relativeSize;
            float scale = size / Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y);
            item.transform.localScale = Vector3.one * scale;
            item.transform.position = new Vector3(bounds.min.x + points[i].x * bounds.size.x, bounds.min.y + points[i].y * bounds.size.y, 0);
            if (item.TryGetComponent<BoxCollider2D>(out var collider))
            { collider.size = renderer.sprite.bounds.size; collider.offset = renderer.sprite.bounds.center; }
            item.Initialize(this, data);
            spawned.Add(item);
            registered.Add(item);
        }
        uiManager.ShowGame(level, Session);
        return true;
    }

    public bool TryCollect(HiddenObjectItem item)
    {
        if (item == null || !registered.Contains(item) || !Session.TryCollect(item.ItemData, item.GetInstanceID())) return false;
        uiManager.MarkFound(item.ItemData, Session.Remaining(item.ItemData));
        uiManager.UpdateProgress(Session);
        if (Session.State == LevelState.Won) uiManager.ShowResult(true);
        return true;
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
        foreach (var item in spawned)
            if (item != null) { item.gameObject.SetActive(false); Destroy(item.gameObject); }
        spawned.Clear();
        registered.Clear();
    }
}
