using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField] private GameObject menuPanel, gamePanel, resultPanel;
    [SerializeField] private Transform levelButtonRoot, targetRoot;
    [SerializeField] private Button levelButtonPrefab;
    [SerializeField] private TargetRow targetRowPrefab;
    [SerializeField] private Text timerText, progressText, levelTitle, resultTitle, menuMessage;
    [SerializeField] private Button retryButton, menuButton, resultRetryButton, resultMenuButton;
    private readonly Dictionary<ItemData, TargetRow> rows = new();
    private int lastSecond = int.MinValue;

    public void Initialize(GameManager manager, IReadOnlyList<LevelData> levels)
    {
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
            button.GetComponentInChildren<Text>().text = level != null ? level.displayName : "Уровень не настроен";
            button.interactable = level != null;
            button.onClick.AddListener(() => manager.StartLevel(index));
        }
    }

    public void ShowMenu()
    {
        menuPanel.SetActive(true);
        gamePanel.SetActive(false);
        resultPanel.SetActive(false);
        menuMessage.text = "Выберите уровень. Найдите все предметы из списка.";
    }

    public void ShowGame(LevelData level, LevelSession session)
    {
        menuPanel.SetActive(false);
        resultPanel.SetActive(false);
        gamePanel.SetActive(true);
        levelTitle.text = level.displayName;
        foreach (Transform child in targetRoot)
        { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        rows.Clear();
        foreach (var item in level.targetItems)
        {
            if (rows.ContainsKey(item)) continue;
            var row = Instantiate(targetRowPrefab, targetRoot);
            row.Initialize(item, session.Remaining(item));
            rows.Add(item, row);
        }
        lastSecond = int.MinValue;
        UpdateTimer(session);
        UpdateProgress(session);
    }

    public void MarkFound(ItemData item, int remaining)
    { if (rows.TryGetValue(item, out var row)) row.SetRemaining(remaining); }
    public void UpdateProgress(LevelSession session) => progressText.text = "Найдено: " + session.FoundCount + " / " + session.TotalCount;

    public void UpdateTimer(LevelSession session)
    {
        int seconds = session.HasTimeLimit ? Mathf.CeilToInt(session.TimeRemaining) : -1;
        if (seconds == lastSecond) return;
        lastSecond = seconds;
        timerText.text = seconds < 0 ? "Без ограничения времени" : "Время: " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    public void ShowResult(bool won)
    {
        resultTitle.text = won ? "Все предметы найдены!" : "Время вышло";
        resultPanel.SetActive(true);
    }

    public void ShowError(string error) { menuMessage.text = error; }
}
