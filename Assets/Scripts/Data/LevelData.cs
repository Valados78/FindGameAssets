using System.Collections.Generic;
using UnityEngine;

public enum TargetDisplayMode
{
    [InspectorName("Только названия")] Names = 0,
    [InspectorName("Только картинки")] Pictures = 1
}

[CreateAssetMenu(fileName = "NewLevel", menuName = "HiddenObject/LevelData")]
public class LevelData : ScriptableObject
{
    [Tooltip("Постоянный уникальный ID для сохранений. Не меняйте после выпуска уровня.")]
    public string levelId = System.Guid.NewGuid().ToString("N");
    public string displayName = "Новая локация";
    public Sprite background;
    [Header("Цели уровня — показываются в списке и собираются")]
    [Tooltip("Добавьте только предметы, которые нужно найти в этом уровне. Повторите запись для нескольких экземпляров.")]
    public List<ItemData> targetItems = new();
    [Tooltip("Как показывать цели в боковом списке. Названия берутся из displayName, картинки — из uiIcon или worldSprite.")]
    public TargetDisplayMode targetDisplayMode = TargetDisplayMode.Names;
    [Header("Декорации — вне списка, не собираются")]
    [Tooltip("Необязательные предметы для отвлечения внимания. На них не реагируют клики.")]
    public List<ItemData> decorationItems = new();
    [Min(0)] public float timeLimit = 120f;
    [Tooltip("Точки на фоне: (0,0) — нижний левый угол, (1,1) — верхний правый.")]
    public List<SpawnPoint> spawnPoints = new();

    public bool TryValidate(out string error)
    {
        if (string.IsNullOrWhiteSpace(levelId)) { error = "Не указан ID уровня для сохранений."; return false; }
        if (background == null) { error = "Не указан фон уровня."; return false; }
        if (targetItems == null || targetItems.Count == 0) { error = "Список целей пуст."; return false; }
        if (float.IsNaN(timeLimit) || float.IsInfinity(timeLimit) || timeLimit < 0)
        { error = "Время должно быть неотрицательным; 0 — без таймера."; return false; }
        int itemCount = targetItems.Count + (decorationItems?.Count ?? 0);
        if (spawnPoints == null || spawnPoints.Count < itemCount)
        { error = "Недостаточно точек размещения."; return false; }
        var ids = new Dictionary<string, ItemData>();
        float largestSize = 0;
        var allItems = new List<ItemData>(targetItems);
        if (decorationItems != null) allItems.AddRange(decorationItems);
        foreach (var item in allItems)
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
            if (p.flag != SpawnPointFlag.far_obj && p.flag != SpawnPointFlag.close_obj)
            { error = "У точки должен быть флаг far_obj или close_obj."; return false; }
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || p.x < 0.09f || p.x > 0.91f || p.y < 0.09f || p.y > 0.91f)
            { error = "Точки должны находиться внутри фона с отступом 9%."; return false; }
            float margin = Mathf.Max(.09f,largestSize * p.SizeMultiplier * .5f + .01f);
            if (p.flag == SpawnPointFlag.close_obj && (p.x < margin || p.x > 1-margin || p.y < margin || p.y > 1-margin))
            { error = "Точка close_obj слишком близко к краю для увеличенного предмета."; return false; }
            for (int j = 0; j < i; j++)
            {
                var other = spawnPoints[j];
                bool enlarged = p.flag == SpawnPointFlag.close_obj || other.flag == SpawnPointFlag.close_obj;
                float enlargedClearance = largestSize * (p.SizeMultiplier + other.SizeMultiplier) * .5f + .01f;
                Vector2 required = enlarged ? Vector2.one * enlargedClearance : clearance + Vector2.one * .01f;
                if (Vector2.Distance(p.Position,other.Position) < .17f ||
                    (Mathf.Abs(p.x-other.x) < required.x && Mathf.Abs(p.y-other.y) < required.y))
                { error = "Точки размещения слишком близко с учётом размеров far_obj / close_obj."; return false; }
            }
        }
        error = null;
        return true;
    }

    [ContextMenu("Создать новый ID (для копии уровня)")]
    private void CreateNewId()
    {
        levelId = System.Guid.NewGuid().ToString("N");
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
