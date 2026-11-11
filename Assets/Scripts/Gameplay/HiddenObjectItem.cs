using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
public class HiddenObjectItem : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private ItemData itemData;
    private GameManager owner;
    private bool collected;
    private bool collectible;
    public ItemData ItemData => itemData;
    public bool CanCollect => collectible && !collected;

    public void Initialize(GameManager manager, ItemData data, bool canCollect = true)
    {
        owner = manager;
        itemData = data;
        collected = false;
        collectible = canCollect;
        GetComponent<Collider2D>().enabled = canCollect;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left || !CanCollect || !isActiveAndEnabled) return;
        if (owner == null || !owner.TryCollect(this)) return;
        collected = true;
        GetComponent<Collider2D>().enabled = false;
        gameObject.SetActive(false);
    }
}
