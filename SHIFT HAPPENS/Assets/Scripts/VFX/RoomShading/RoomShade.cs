using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class RoomShade : MonoBehaviour, IRoomShade
{
    private static Sprite squareSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        squareSprite = null;
    }

    private SpriteRenderer spriteRenderer;
    private RoomShadeSettings settings;
    private float currentAlpha;
    private float targetAlpha;

    public void Initialize(Rect bounds, RoomShadeSettings shadeSettings)
    {
        settings = shadeSettings;
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetSquareSprite();
        spriteRenderer.sortingLayerID = settings.SortingLayerID;
        spriteRenderer.sortingOrder = settings.SortingOrder;

        transform.position = new Vector3(bounds.center.x, bounds.center.y, transform.position.z);
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(bounds.width / parentScale.x, bounds.height / parentScale.y, 1f);

        SetLit(false, true);
    }

    public void SetLit(bool lit, bool instant)
    {
        if (settings == null) return;

        targetAlpha = lit ? 0f : settings.ShadeColor.a;

        if (instant || settings.FadeDuration <= 0f)
        {
            ApplyAlpha(targetAlpha);
            enabled = false;
            return;
        }

        enabled = !Mathf.Approximately(currentAlpha, targetAlpha);
    }

    private void Update()
    {
        if (settings == null)
        {
            enabled = false;
            return;
        }

        float step = settings.ShadeColor.a / settings.FadeDuration * Time.unscaledDeltaTime;
        ApplyAlpha(Mathf.MoveTowards(currentAlpha, targetAlpha, step));

        if (Mathf.Approximately(currentAlpha, targetAlpha)) enabled = false;
    }

    private void ApplyAlpha(float alpha)
    {
        currentAlpha = alpha;

        Color color = settings.ShadeColor;
        color.a = alpha;
        spriteRenderer.color = color;
        spriteRenderer.enabled = alpha > 0f;
    }

    private static Sprite GetSquareSprite()
    {
        if (squareSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            squareSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            squareSprite.name = "Room Shade Square";
        }

        return squareSprite;
    }
}
