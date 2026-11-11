using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "HiddenObject/ItemData")]
public class ItemData : ScriptableObject
{
    public string itemId;
    [Tooltip("Название для поиска по словам, например ВАЗА.")]
    public string displayName;
    public Sprite uiIcon;
    public Sprite worldSprite;
    [TextArea] public string clue;
    [Range(0.02f, 0.15f)] public float relativeSize = 0.045f;
    public Sprite WorldSprite => worldSprite != null ? worldSprite : uiIcon;
}
