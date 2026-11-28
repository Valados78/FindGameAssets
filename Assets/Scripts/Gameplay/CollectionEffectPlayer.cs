using System.Collections.Generic;
using UnityEngine;

// The collection logic only asks this component to play a replaceable prefab.
public sealed class CollectionEffectPlayer : MonoBehaviour
{
    [SerializeField, Tooltip("Замените префаб здесь, чтобы поменять эффект нахождения. Пустое поле отключает эффект.")]
    private GameObject effectPrefab;
    [SerializeField, Min(.1f), Tooltip("Время до удаления эффекта. Для нового префаба можно увеличить.")]
    private float effectLifetime = .8f;
    [SerializeField, Min(.01f), Tooltip("Размер эффекта относительно найденного предмета.")]
    private float sizeMultiplier = 1.1f;
    private readonly List<GameObject> instances = new();

    public void Play(SpriteRenderer item)
    {
        if (!isActiveAndEnabled || effectPrefab == null || item == null) return;
        instances.RemoveAll(instance => instance == null);
        var effect = Instantiate(effectPrefab, item.bounds.center, Quaternion.identity, transform);
        float size = Mathf.Max(item.bounds.size.x, item.bounds.size.y) * sizeMultiplier;
        effect.transform.localScale = effectPrefab.transform.localScale * Mathf.Max(size, .01f);
        // Sorting keeps particles above the location, without enabling lights or bloom.
        foreach (var renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            renderer.sortingLayerID = item.sortingLayerID;
            renderer.sortingOrder = item.sortingOrder + 1;
        }
        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            particles.Play(false);
        instances.Add(effect);
        Destroy(effect, effectLifetime);
    }

    public void Clear()
    {
        foreach (var instance in instances)
            if (instance != null) { instance.SetActive(false); Destroy(instance); }
        instances.Clear();
    }

    private void OnDisable() => Clear();
}
