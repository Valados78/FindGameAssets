using UnityEngine;
using UnityEngine.UI;

public class TargetRow : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Text label;
    private ItemData data;
    private int total;
    private TargetDisplayMode mode;

    public void Initialize(ItemData item, int count, TargetDisplayMode displayMode)
    {
        data = item;
        total = count;
        mode = displayMode;
        bool pictures = mode == TargetDisplayMode.Pictures;
        icon.gameObject.SetActive(pictures);
        icon.sprite = item.uiIcon != null ? item.uiIcon : item.WorldSprite;
        icon.preserveAspect = true;
        icon.useSpriteMesh = false;
        Place(icon.rectTransform, new Vector2(.1f, .08f), new Vector2(.9f, .92f));
        Place(label.rectTransform, pictures ? new Vector2(.65f, 0) : new Vector2(.03f, .02f), new Vector2(.97f, .98f));
        label.alignment = pictures ? TextAnchor.LowerRight : TextAnchor.MiddleLeft;
        var layout = GetComponent<LayoutElement>();
        if (layout != null) layout.preferredHeight = pictures ? 76 : 52;
        SetRemaining(count);
    }

    public void SetRemaining(int count)
    {
        bool found = count == 0;
        label.text = mode == TargetDisplayMode.Pictures
            ? (found ? "✓" : total > 1 ? "× " + count : "")
            : (found ? "✓ " + data.displayName : data.displayName + (total > 1 ? " × " + count : ""));
        label.gameObject.SetActive(label.text.Length > 0);
        label.color = found ? new Color(0.45f, 0.78f, 0.62f) : new Color(0.96f, 0.92f, 0.8f);
        icon.color = found ? new Color(1, 1, 1, 0.25f) : Color.white;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
