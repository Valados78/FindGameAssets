using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
public class HiddenObjectItem : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private ItemData itemData;
    private GameManager owner;
    private bool collected;
    public ItemData ItemData => itemData;

    public void Initialize(GameManager manager, ItemData data)
    {
        owner = manager;
        itemData = data;
        collected = false;
        GetComponent<Collider2D>().enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left || collected || !isActiveAndEnabled) return;
        if (owner == null || !owner.TryCollect(this)) return;
        collected = true;
        GetComponent<Collider2D>().enabled = false;
        gameObject.SetActive(false);
    }
}
