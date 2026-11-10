using UnityEngine;
using UnityEngine.UI;

public class TargetRow : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Text label;
    private ItemData data;
    private int total;

    public void Initialize(ItemData item, int count)
    {
        data = item;
        total = count;
        icon.sprite = item.uiIcon != null ? item.uiIcon : item.WorldSprite;
        SetRemaining(count);
    }

    public void SetRemaining(int count)
    {
        bool found = count == 0;
        label.text = found ? "✓ " + data.displayName : data.displayName + (total > 1 ? " × " + count : "");
        label.color = found ? new Color(0.45f, 0.78f, 0.62f) : new Color(0.96f, 0.92f, 0.8f);
        icon.color = found ? new Color(1, 1, 1, 0.25f) : Color.white;
    }
}
