using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ShiftHappens.Input;
using ShiftHappens.Localization;
using ShiftHappens.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public class CreditsRoll : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private CreditsData data;

    [Header("Layout")]
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text headingTemplate;
    [SerializeField] private TMP_Text roleTemplate;
    [SerializeField] private TMP_Text namesTemplate;
    [SerializeField] private TMP_Text tasksTemplate;
    [SerializeField] private TMP_Text closingTemplate;
    [SerializeField] private Image logoTemplate;
    [SerializeField] private string taskSeparator = " · ";
    [SerializeField, Min(0f)] private float columnGap = 60f;
    [SerializeField, Min(0f)] private float sectionSpacing = 120f;
    [SerializeField, Min(0f)] private float entrySpacing = 40f;
    [SerializeField, Min(0f)] private float memberSpacing = 16f;
    [SerializeField, Min(0f)] private float logoSpacing = 40f;

    [Header("Role Style")]
    [SerializeField] private Sprite roleUnderline;
    [SerializeField] private Color roleUnderlineColor = Color.white;

    [Header("Name Style")]
    [SerializeField] private Color[] nameInks = new Color[0];
    [SerializeField] private Sprite nameMarker;
    [SerializeField] private Color[] nameHighlights = new Color[0];
    [SerializeField, Min(0f)] private float nameTilt = 1.5f;
    [SerializeField, Min(0.01f)] private float markerRevealDuration = 0.35f;
    [SerializeField, Range(0f, 1f)] private float markerRevealLine = 0.3f;

    [Header("Playback")]
    [SerializeField, Min(0f)] private float startDelay = 0.5f;
    [SerializeField, Min(0f)] private float scrollSpeed = 30f;
    [SerializeField, Min(1f)] private float fastForwardMultiplier = 4f;
    [SerializeField] private InputActionReference fastForwardAction;
    [SerializeField, Min(0f)] private float closingHoldSeconds = 1f;

    [Header("Manual Scroll")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private InputActionReference scrollAction;
    [SerializeField, Min(0f)] private float manualScrollSpeed = 600f;

    [Header("Auto Scroll Toggle")]
    [SerializeField] private Toggle autoScrollToggle;

    [Header("End")]
    [SerializeField] private UnityEvent onFinished;

    private readonly StickyHeadingController stickyHeadings = new StickyHeadingController();
    private CreditsLayoutBuilder builder;
    private CreditsBuildResult built;
    private float edgePadding;
    private float endY;
    private float delayTimer;
    private float holdTimer;
    private bool finished;
    private bool autoScroll = true;

    public bool IsFinished => finished;
    public bool IsAutoScrolling => autoScroll;

    private void Awake()
    {
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);

        HideTemplate(headingTemplate);
        HideTemplate(roleTemplate);
        HideTemplate(namesTemplate);
        HideTemplate(tasksTemplate);
        HideTemplate(closingTemplate);
        HideTemplate(logoTemplate);

        builder = new CreditsLayoutBuilder(new CreditsLayoutConfig(
            content,
            headingTemplate,
            roleTemplate,
            namesTemplate,
            tasksTemplate,
            closingTemplate,
            logoTemplate,
            taskSeparator,
            columnGap,
            sectionSpacing,
            entrySpacing,
            memberSpacing,
            logoSpacing,
            roleUnderline,
            roleUnderlineColor,
            nameInks,
            nameMarker,
            nameHighlights,
            nameTilt));
    }

    private void OnEnable()
    {
        Translations.Changed += HandleTranslationsChanged;
        if (autoScrollToggle != null) autoScrollToggle.onValueChanged.AddListener(HandleAutoScrollToggled);
        Build();
        SetAutoScroll(CreditsSettings.AutoScroll);
    }

    private void OnDisable()
    {
        Translations.Changed -= HandleTranslationsChanged;
        if (autoScrollToggle != null) autoScrollToggle.onValueChanged.RemoveListener(HandleAutoScrollToggled);
    }

    private void HandleAutoScrollToggled(bool enabled)
    {
        CreditsSettings.SetAutoScroll(enabled);
        SetAutoScroll(enabled);
    }

    private void HandleTranslationsChanged()
    {
        Build();
        SetAutoScroll(autoScroll);
    }

    private void Update()
    {
        if (!autoScroll)
        {
            ManualScroll();
            return;
        }

        float deltaTime = Time.unscaledDeltaTime;

        if (delayTimer > 0f)
        {
            delayTimer -= deltaTime;
            return;
        }

        float speed = scrollSpeed * (IsFastForwarding() ? fastForwardMultiplier : 1f);
        Vector2 position = content.anchoredPosition;

        if (position.y < endY)
        {
            position.y = Mathf.Min(position.y + speed * deltaTime, endY);
            content.anchoredPosition = position;
            return;
        }

        holdTimer += deltaTime * (IsFastForwarding() ? fastForwardMultiplier : 1f);
        if (built.ClosingInstance == null || holdTimer >= closingHoldSeconds) Finish();
    }

    private void LateUpdate()
    {
        stickyHeadings.Update(content.anchoredPosition.y, edgePadding);
        RevealMarkers();
    }

    private float MarkerRevealY(Rect area)
    {
        if (autoScroll) return area.yMin + area.height * markerRevealLine;

        float range = content.rect.height - area.height;
        float progress = range > 0f ? Mathf.Clamp01(content.anchoredPosition.y / range) : 1f;
        return Mathf.Lerp(area.yMax, area.yMin, progress);
    }

    private void RevealMarkers()
    {
        IReadOnlyList<Image> markers = builder.Markers;
        if (markers.Count == 0) return;

        Rect area = viewport.rect;
        float revealY = MarkerRevealY(area);
        float step = Time.unscaledDeltaTime / markerRevealDuration;

        for (int i = 0; i < markers.Count; i++)
        {
            Image marker = markers[i];
            if (marker == null) continue;

            float y = viewport.InverseTransformPoint(marker.rectTransform.position).y;
            float target = y >= revealY ? 1f : 0f;
            if (Mathf.Approximately(marker.fillAmount, target)) continue;

            bool visible = y >= area.yMin && y <= area.yMax;
            marker.fillAmount = visible ? Mathf.MoveTowards(marker.fillAmount, target, step) : target;
        }
    }

    public void Restart() => SetAutoScroll(true);

    public void SetAutoScroll(bool enabled)
    {
        autoScroll = enabled;
        MeasureLayout();

        if (enabled) StartRoll();
        else StartFreeScroll();

        if (autoScrollToggle != null) autoScrollToggle.SetIsOnWithoutNotify(enabled);
        stickyHeadings.Update(content.anchoredPosition.y, edgePadding, true);
    }

    public void Build()
    {
        ApplyEdgePadding();
        built = builder.Build(data, stickyHeadings);
    }

    private void StartRoll()
    {
        if (scrollRect != null) scrollRect.enabled = false;
        SetScrollbarVisible(false);

        content.anchoredPosition = new Vector2(content.anchoredPosition.x, edgePadding - viewport.rect.height);
        delayTimer = startDelay;
        holdTimer = 0f;
        finished = false;
    }

    private void StartFreeScroll()
    {
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);

        if (scrollRect != null)
        {
            scrollRect.enabled = true;
            scrollRect.StopMovement();
        }

        SetScrollbarVisible(true);
    }

    private void MeasureLayout()
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        float viewportHeight = viewport.rect.height;

        if (built.ClosingGap != null && built.ClosingInstance != null)
        {
            built.ClosingGap.minHeight = Mathf.Max(sectionSpacing, (viewportHeight - built.ClosingInstance.rect.height) * 0.5f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        float contentHeight = content.rect.height - edgePadding;

        endY = built.ClosingInstance != null
            ? contentHeight - (viewportHeight + built.ClosingInstance.rect.height) * 0.5f
            : contentHeight;
    }

    private void Finish()
    {
        finished = true;
        SetAutoScroll(false);
        onFinished.Invoke();
    }

    private void SetScrollbarVisible(bool visible)
    {
        if (scrollRect != null && scrollRect.verticalScrollbar != null)
            scrollRect.verticalScrollbar.gameObject.SetActive(visible);
    }

    private void ApplyEdgePadding()
    {
        RectMask2D mask = viewport.GetComponent<RectMask2D>();
        edgePadding = mask != null ? mask.softness.y : 0f;

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null) return;

        int padding = Mathf.RoundToInt(edgePadding);
        layout.padding = new RectOffset(layout.padding.left, layout.padding.right, padding, padding);
    }

    private void ManualScroll()
    {
        if (scrollRect == null) return;

        float input = scrollAction.ReadValueOrDefault<Vector2>().y;
        if (Mathf.Approximately(input, 0f)) return;

        float range = content.rect.height - viewport.rect.height;
        if (range <= 0f) return;

        float delta = input * manualScrollSpeed * Time.unscaledDeltaTime / range;
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition + delta);
    }

    private bool IsFastForwarding() => fastForwardAction.IsHeld();

    private static void HideTemplate(Component template)
    {
        if (template != null) template.gameObject.SetActive(false);
    }
}
