using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HighlightSensor : MonoBehaviour
{
    [Tooltip("Layers whose colliders count as highlightable. Exclude helper triggers like FadeZone.")]
    [SerializeField] private LayerMask highlightableLayers = ~0;

    private readonly Dictionary<IHighlightable, HashSet<Collider2D>> inRange =
        new Dictionary<IHighlightable, HashSet<Collider2D>>();
    private readonly Dictionary<Collider2D, IHighlightable> cache =
        new Dictionary<Collider2D, IHighlightable>();

    private bool IsOnHighlightableLayer(Collider2D other)
    {
        return (highlightableLayers.value & (1 << other.gameObject.layer)) != 0;
    }

    private IHighlightable HighlightableOf(Collider2D other)
    {
        if (cache.TryGetValue(other, out IHighlightable cached)) return cached;

        IHighlightable found = other.GetComponentInParent<IHighlightable>(true);
        cache[other] = found;
        return found;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsOnHighlightableLayer(other)) return;

        IHighlightable highlightable = HighlightableOf(other);
        if (highlightable == null) return;

        if (!inRange.TryGetValue(highlightable, out HashSet<Collider2D> colliders))
        {
            colliders = new HashSet<Collider2D>();
            inRange.Add(highlightable, colliders);
        }

        bool wasEmpty = colliders.Count == 0;
        colliders.Add(other);

        if (wasEmpty) highlightable.SetHighlighted(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsOnHighlightableLayer(other)) return;

        IHighlightable highlightable = HighlightableOf(other);
        if (highlightable == null) return;
        if (!inRange.TryGetValue(highlightable, out HashSet<Collider2D> colliders)) return;
        if (!colliders.Remove(other)) return;

        if (colliders.Count > 0) return;

        inRange.Remove(highlightable);
        highlightable.SetHighlighted(false);
    }

    private void LateUpdate()
    {
        HighlightVFX.TickAllActive();
    }

    private void OnDisable()
    {
        foreach (IHighlightable highlightable in inRange.Keys)
        {
            if (highlightable as Object != null) highlightable.SetHighlighted(false);
        }
        inRange.Clear();
    }
}
