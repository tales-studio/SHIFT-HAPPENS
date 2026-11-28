using UnityEngine;

[DisallowMultipleComponent]
public class SquizoSprite : MonoBehaviour, IRealityView
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpritePair[] pairs = new SpritePair[0];

    private RealityLayer roomLayer;
    private RealityLayer taskLayer;
    private bool hasTaskLayer;
    private Sprite lastShown;

    public RealityLayer Layer => hasTaskLayer ? taskLayer : roomLayer;
    public Vector2 Position => transform.position;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void OnEnable()
    {
        Apply();
        RealityViews.Register(this);
    }

    private void OnDisable()
    {
        RealityViews.Unregister(this);
        if (spriteRenderer != null) spriteRenderer.sprite = NormalOf(spriteRenderer.sprite);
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

        Sprite current = spriteRenderer.sprite;
        Sprite wanted = Layer == RealityLayer.Squizo ? SquizoOf(current) : NormalOf(current);

        spriteRenderer.sprite = wanted;
        lastShown = wanted;
    }

    private Sprite SquizoOf(Sprite sprite)
    {
        foreach (SpritePair pair in pairs)
        {
            if (pair.normal == sprite && pair.squizo != null) return pair.squizo;
        }

        return sprite;
    }

    private Sprite NormalOf(Sprite sprite)
    {
        foreach (SpritePair pair in pairs)
        {
            if (pair.squizo == sprite && pair.normal != null) return pair.normal;
        }

        return sprite;
    }
}
