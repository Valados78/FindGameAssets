using System.Collections.Generic;

public enum LevelState { Menu, Playing, Won, Lost }

// Правила поиска не зависят от UI, сцены или частоты кадров.
public sealed class LevelSession
{
    private readonly Dictionary<ItemData, int> remaining = new();
    private readonly HashSet<int> collected = new();
    public LevelState State { get; private set; } = LevelState.Menu;
    public int FoundCount { get; private set; }
    public int TotalCount { get; private set; }
    public float TimeRemaining { get; private set; }
    public bool HasTimeLimit { get; private set; }

    public void Begin(LevelData level)
    {
        if (level == null || !level.TryValidate(out _))
            throw new System.ArgumentException("Уровень не настроен.", nameof(level));
        remaining.Clear();
        collected.Clear();
        foreach (var item in level.targetItems) remaining[item] = Remaining(item) + 1;
        FoundCount = 0;
        TotalCount = level.targetItems.Count;
        TimeRemaining = level.timeLimit;
        HasTimeLimit = level.timeLimit > 0;
        State = LevelState.Playing;
    }

    public int Remaining(ItemData item) => item != null && remaining.TryGetValue(item, out int count) ? count : 0;

    public bool TryCollect(ItemData item, int instanceId)
    {
        if (State != LevelState.Playing || Remaining(item) <= 0 || !collected.Add(instanceId)) return false;
        remaining[item]--;
        FoundCount++;
        if (FoundCount == TotalCount) State = LevelState.Won;
        return true;
    }

    public void Tick(float deltaTime)
    {
        if (State != LevelState.Playing || !HasTimeLimit || deltaTime <= 0 || float.IsNaN(deltaTime)) return;
        TimeRemaining = UnityEngine.Mathf.Max(0, TimeRemaining - deltaTime);
        if (TimeRemaining <= 0) State = LevelState.Lost;
    }

    public void ReturnToMenu() => State = LevelState.Menu;
}
