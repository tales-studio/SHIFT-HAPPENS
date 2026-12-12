using TMPro;
using UnityEngine;
using ShiftHappens.UI;
using ShiftHappens.Input;

[DisallowMultipleComponent]
public class InteractSign : MonoBehaviour
{
    [SerializeField] private string fallbackText = "E";
    [SerializeField] private TextRole role = TextRole.Title;
    [SerializeField] private float fontSize = 8f;
    [SerializeField] private Color color = Color.white;
    [SerializeField] private Material material;
    [SerializeField] private float heightOffset = 0.6f;
    [SerializeField] private int sortingOrder = 2000;
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.75f);
    [SerializeField] private Vector2 backgroundPadding = new Vector2(0.3f, 0.18f);
    [SerializeField] private Sprite frame;
    [SerializeField, Min(0.01f)] private float frameScale = 0.6f;
    [SerializeField] private float tilt;

    private TextMeshPro sign;
    private Transform background;
    private SpriteRenderer backgroundRenderer;
    private Texture2D backgroundTexture;
    private Sprite backgroundSprite;
    private IPlayerInput input;
    private IInputPrompts prompts;

    private void Awake()
    {
        input = GetComponent<IPlayerInput>();
        CreateSign();
    }

    private void OnEnable()
    {
        prompts = InputServices.Prompts;
        prompts.Changed += RefreshText;
        RefreshText();
    }

    private void OnDisable()
    {
        prompts.Changed -= RefreshText;
        Hide();
    }

    private void OnDestroy()
    {
        if (sign != null) Destroy(sign.gameObject);
        if (backgroundSprite != null) Destroy(backgroundSprite);
        if (backgroundTexture != null) Destroy(backgroundTexture);
    }

    public void Show(Vector3 anchor)
    {
        if (sign == null) return;

        Vector3 targetPos = anchor + Vector3.up * heightOffset;
        if ((sign.transform.position - targetPos).sqrMagnitude > 0.000001f)
            sign.transform.position = targetPos;
        if (!sign.gameObject.activeSelf)
            sign.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (sign != null && sign.gameObject.activeSelf)
            sign.gameObject.SetActive(false);
    }

    private void CreateSign()
    {
        GameObject signObject = new GameObject("InteractSign");
        sign = signObject.AddComponent<TextMeshPro>();
        signObject.AddComponent<TextStyle>().SetRole(role);
        sign.text = fallbackText;
        sign.fontSize = fontSize;
        sign.fontStyle = FontStyles.Bold;
        sign.color = color;
        sign.alignment = TextAlignmentOptions.Bottom;
        sign.textWrappingMode = TextWrappingModes.NoWrap;
        sign.rectTransform.sizeDelta = new Vector2(2f, 2f);
        sign.rectTransform.pivot = new Vector2(0.5f, 0f);
        if (material != null) sign.fontSharedMaterial = material;
        sign.sortingOrder = sortingOrder;
        sign.transform.rotation = Quaternion.Euler(0f, 0f, tilt);
        CreateBackground();
        signObject.SetActive(false);
    }

    private void CreateBackground()
    {
        GameObject backgroundObject = new GameObject("Background");
        backgroundObject.transform.SetParent(sign.transform, false);

        backgroundRenderer = backgroundObject.AddComponent<SpriteRenderer>();
        backgroundRenderer.sortingOrder = sortingOrder - 1;

        if (frame != null)
        {
            backgroundRenderer.sprite = frame;
            backgroundRenderer.drawMode = SpriteDrawMode.Sliced;
            backgroundRenderer.color = backgroundColor;
            backgroundObject.transform.localScale = Vector3.one * frameScale;
        }
        else
        {
            backgroundTexture = new Texture2D(1, 1);
            backgroundTexture.SetPixel(0, 0, Color.white);
            backgroundTexture.Apply();
            backgroundSprite = Sprite.Create(backgroundTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            backgroundRenderer.sprite = backgroundSprite;
            backgroundRenderer.color = new Color(backgroundColor.r, backgroundColor.g, backgroundColor.b, Mathf.Min(backgroundColor.a, 0.9f));
        }

        background = backgroundObject.transform;
        FitBackground();
    }

    private void RefreshText()
    {
        if (sign == null) return;

        string label = input != null ? input.InteractPrompt : null;
        sign.text = string.IsNullOrEmpty(label) ? fallbackText : label;
        FitBackground();
    }

    private void FitBackground()
    {
        if (background == null) return;

        sign.ForceMeshUpdate(true);
        Bounds textBounds = sign.textBounds;
        background.localPosition = new Vector3(textBounds.center.x, textBounds.center.y, 0f);
        Vector2 size = new Vector2(
            textBounds.size.x + backgroundPadding.x * 2f,
            textBounds.size.y + backgroundPadding.y * 2f);

        if (frame != null)
        {
            backgroundRenderer.size = size / frameScale;
            return;
        }

        background.localScale = new Vector3(size.x, size.y, 1f);
    }
}
