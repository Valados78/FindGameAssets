using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewLevel", menuName = "HiddenObject/LevelData")]
public class LevelData : ScriptableObject
{
    public string displayName = "Новая локация";
    public Sprite background;
    public List<ItemData> targetItems = new();
    [Min(0)] public float timeLimit = 120f;
    [Tooltip("Точки на фоне: (0,0) — нижний левый угол, (1,1) — верхний правый.")]
    public List<Vector2> spawnPoints = new();

    public bool TryValidate(out string error)
    {
        if (background == null) { error = "Не указан фон уровня."; return false; }
        if (targetItems == null || targetItems.Count == 0) { error = "Список целей пуст."; return false; }
        if (float.IsNaN(timeLimit) || float.IsInfinity(timeLimit) || timeLimit < 0)
        { error = "Время должно быть неотрицательным; 0 — без таймера."; return false; }
        if (spawnPoints == null || spawnPoints.Count < targetItems.Count)
        { error = "Недостаточно точек размещения."; return false; }
        var ids = new Dictionary<string, ItemData>();
        float largestSize = 0;
        foreach (var item in targetItems)
        {
            if (item == null || item.WorldSprite == null || string.IsNullOrWhiteSpace(item.itemId) || string.IsNullOrWhiteSpace(item.displayName))
            { error = "У каждой цели должны быть ID, название и спрайт."; return false; }
            if (ids.TryGetValue(item.itemId, out var other) && other != item)
            { error = "Разные предметы используют одинаковый ID: " + item.itemId; return false; }
            ids[item.itemId] = item;
            if (float.IsNaN(item.relativeSize) || item.relativeSize < 0.02f || item.relativeSize > 0.15f)
            { error = "Некорректный размер предмета."; return false; }
            largestSize = Mathf.Max(largestSize, item.relativeSize);
        }
        Vector2 backgroundSize = background.bounds.size;
        float shortSide = Mathf.Min(backgroundSize.x, backgroundSize.y);
        Vector2 clearance = new Vector2(shortSide / backgroundSize.x, shortSide / backgroundSize.y) * largestSize;
        for (int i = 0; i < spawnPoints.Count; i++)
        {
            var p = spawnPoints[i];
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || p.x < 0.09f || p.x > 0.91f || p.y < 0.09f || p.y > 0.91f)
            { error = "Точки должны находиться внутри фона с отступом 9%."; return false; }
            for (int j = 0; j < i; j++)
                if (Vector2.Distance(p, spawnPoints[j]) < 0.17f ||
                    (Mathf.Abs(p.x-spawnPoints[j].x) < clearance.x + 0.01f && Mathf.Abs(p.y-spawnPoints[j].y) < clearance.y + 0.01f))
                { error = "Точки размещения слишком близко: предметы могут перекрываться."; return false; }
        }
        error = null;
        return true;
    }
}
