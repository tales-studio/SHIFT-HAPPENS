using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class SquizoSprite : MonoBehaviour, IRealityView
{
    private static readonly List<Collider2D> colliderBuffer = new List<Collider2D>();

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SquizoPalette palette;

    private readonly HashSet<RealityRegion> squizoSources = new HashSet<RealityRegion>();

    private Sprite normalSprite;
    private Sprite lastShown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        colliderBuffer.Clear();
    }

    public RealityLayer Layer => squizoSources.Count > 0 ? RealityLayer.Squizo : RealityLayer.Normal;
    public Vector2 Position => transform.position;

    public bool HasSolidCollider()
    {
        colliderBuffer.Clear();
        GetComponentsInChildren(false, colliderBuffer);
        for (int i = 0; i < colliderBuffer.Count; i++)
        {
            if (colliderBuffer[i].enabled && !colliderBuffer[i].isTrigger) return true;
        }
        return false;
    }

    public Rect WorldBounds()
    {
        Sprite sprite = spriteRenderer != null ? spriteRenderer.sprite : null;
        if (sprite == null) return new Rect(Position, Vector2.zero);

        Transform target = spriteRenderer.transform;
        Vector2 a = target.TransformPoint(sprite.bounds.min);
        Vector2 b = target.TransformPoint(sprite.bounds.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (palette == null) Debug.LogWarning($"{name}: this SquizoSprite has no SquizoPalette.", this);
    }

    private void OnEnable()
    {
        Apply();
        RealityViews.Register(this);
    }

    private void OnDisable()
    {
        RealityViews.Unregister(this);
        SquizoSpriteWatcher.Unwatch(this);
        RestoreNormal();
    }

    public void RefreshIfChanged()
    {
        if (spriteRenderer != null && spriteRenderer.sprite != lastShown) Apply();
    }

    public void SetLayer(RealityRegion source, RealityLayer layer)
    {
        if (layer == RealityLayer.Squizo) squizoSources.Add(source);
        else squizoSources.Remove(source);

        Apply();
    }

    [ContextMenu("Set Normal")]
    private void SetNormalFromMenu() => SetLayer(null, RealityLayer.Normal);

    [ContextMenu("Set Squizo")]
    private void SetSquizoFromMenu() => SetLayer(null, RealityLayer.Squizo);

    private void Apply()
    {
        if (!isActiveAndEnabled || spriteRenderer == null) return;

        if (spriteRenderer.sprite != lastShown) normalSprite = spriteRenderer.sprite;

        bool squizo = Layer == RealityLayer.Squizo;
        Sprite wanted = squizo ? SquizoOf(normalSprite) : normalSprite;
        spriteRenderer.sprite = wanted;
        lastShown = wanted;

        if (squizo) SquizoSpriteWatcher.Watch(this);
        else SquizoSpriteWatcher.Unwatch(this);
    }

    private void RestoreNormal()
    {
        if (spriteRenderer == null || spriteRenderer.sprite != lastShown) return;

        spriteRenderer.sprite = normalSprite;
        lastShown = normalSprite;
    }

    private Sprite SquizoOf(Sprite sprite)
    {
        Sprite squizo = palette != null ? palette.SquizoOf(sprite) : null;
        return squizo != null ? squizo : sprite;
    }
}
