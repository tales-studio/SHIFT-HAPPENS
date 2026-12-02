using UnityEngine;

[DisallowMultipleComponent]
public class SquizoSprite : MonoBehaviour, IRealityView
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SquizoPalette palette;

    private RealityLayer roomLayer;
    private RealityLayer taskLayer;
    private bool hasTaskLayer;
    private Sprite normalSprite;
    private Sprite lastShown;

    public RealityLayer Layer => hasTaskLayer ? taskLayer : roomLayer;
    public Vector2 Position => transform.position;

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
        RestoreNormal();
    }

    private void LateUpdate()
    {
        if (spriteRenderer != null && spriteRenderer.sprite != lastShown) Apply();
    }

    public void SetLayer(RealityLayer layer)
    {
        roomLayer = layer;
        Apply();
    }

    public void SetTaskLayer(RealityLayer layer)
    {
        taskLayer = layer;
        hasTaskLayer = true;
        Apply();
    }

    public void ClearTaskLayer()
    {
        hasTaskLayer = false;
        Apply();
    }

    [ContextMenu("Set Normal")]
    private void SetNormalFromMenu() => SetLayer(RealityLayer.Normal);

    [ContextMenu("Set Squizo")]
    private void SetSquizoFromMenu() => SetLayer(RealityLayer.Squizo);

    private void Apply()
    {
        if (!isActiveAndEnabled || spriteRenderer == null) return;

        if (spriteRenderer.sprite != lastShown) normalSprite = spriteRenderer.sprite;

        Sprite wanted = Layer == RealityLayer.Squizo ? SquizoOf(normalSprite) : normalSprite;
        spriteRenderer.sprite = wanted;
        lastShown = wanted;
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
