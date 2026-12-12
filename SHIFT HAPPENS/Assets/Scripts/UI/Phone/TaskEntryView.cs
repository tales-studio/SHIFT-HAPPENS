using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ShiftHappens.Localization;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class TaskEntryView : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Text timeLabel;
    [SerializeField] private RectTransform timeBar;
    [SerializeField] private Image timeBarImage;
    [SerializeField] private GameObject newMarker;
    [SerializeField] private RectTransform newDot;
    [SerializeField, Min(0f)] private float dotGap = 7f;
    [SerializeField] private Image accent;
    [SerializeField] private Image icon;
    [SerializeField] private Image iconBackground;
    [SerializeField] private Color iconBackgroundColor = new Color(0.93f, 0.9f, 0.85f);
    [SerializeField, Range(0f, 1f)] private float iconTint = 0.4f;
    [SerializeField] private Color normalColor = new Color(0.36f, 0.82f, 0.48f);
    [SerializeField] private Color warningColor = new Color(1f, 0.78f, 0.25f);
    [SerializeField] private Color urgentColor = new Color(0.9f, 0.2f, 0.2f);
    [SerializeField] private Color idleColor = new Color(0.4f, 0.72f, 1f);

    private TaskLogic task;
    private Action<TaskEntryView> onFinished;
    private float shownRemaining = -1f;
    private bool hasExpiration;
    private bool boundTranslations;
    private float? labelBottom;

    public RectTransform Rect => (RectTransform)transform;
    public bool IsNew { get; private set; }

    private void Awake()
    {
        UIFillHelper.ConfigureHorizontalFill(timeBarImage);
    }

    public void SetNew(bool isNew)
    {
        IsNew = isNew;
        if (newMarker != null) newMarker.SetActive(isNew);
        if (newDot != null) newDot.gameObject.SetActive(isNew);
        PlaceDot();
    }

    public void SetTicking(bool ticking) => enabled = ticking && hasExpiration;

    public void Bind(TaskLogic taskLogic, string createdAt, Action<TaskEntryView> finished)
    {
        Unbind();

        task = taskLogic;
        onFinished = finished;
        hasExpiration = task.Data.expirationSeconds > 0f;
        shownRemaining = -1f;

        ShowName();
        ShowIcon();
        if (timeLabel != null) timeLabel.text = createdAt;
        if (timeBar != null && timeBar.parent != null) timeBar.parent.gameObject.SetActive(hasExpiration);
        FitLabel();
        UIFillHelper.ConfigureHorizontalFill(timeBarImage);
        ApplyAccent(idleColor);
        task.ActiveChanged += HandleActiveChanged;
        Translations.Changed += HandleTranslationsChanged;
        boundTranslations = true;

        SetNew(true);

        UpdateTimeBar();
    }

    public void Unbind()
    {
        if (task != null)
        {
            task.ActiveChanged -= HandleActiveChanged;
            task = null;
        }

        if (boundTranslations)
        {
            Translations.Changed -= HandleTranslationsChanged;
            boundTranslations = false;
        }

        onFinished = null;
        hasExpiration = false;
        shownRemaining = -1f;
        enabled = false;
    }

    private void Update()
    {
        UpdateTimeBar();
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private void ShowName()
    {
        label.text = Translations.Get(task.Data.displayName);
    }

    private void FitLabel()
    {
        RectTransform rect = label.rectTransform;
        if (labelBottom == null) labelBottom = rect.offsetMin.y;

        float bottom = hasExpiration ? labelBottom.Value : -rect.offsetMax.y;
        rect.offsetMin = new Vector2(rect.offsetMin.x, bottom);
    }

    private void ShowIcon()
    {
        if (icon == null) return;

        Sprite sprite = task.Data.icon;
        if (sprite == null)
        {
            SpriteRenderer source = task.GetComponentInChildren<SpriteRenderer>(true);
            if (source != null) sprite = source.sprite;
        }

        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.gameObject.SetActive(sprite != null);
    }

    private void HandleTranslationsChanged()
    {
        if (task == null) return;

        ShowName();
        PlaceDot();
    }

    private void PlaceDot()
    {
        if (newDot == null) return;

        float reserved = IsNew ? dotGap : 0f;
        label.margin = new Vector4(0f, 0f, reserved, 0f);
    }

    private void UpdateTimeBar()
    {
        if (task == null || timeBarImage == null) return;

        float remaining = task.NormalizedTime;
        if (Mathf.Approximately(remaining, shownRemaining)) return;

        shownRemaining = remaining;
        timeBarImage.fillAmount = remaining;

        Color color = UrgencyColor(remaining);
        timeBarImage.color = color;
        if (hasExpiration) ApplyAccent(color);
    }

    private void ApplyAccent(Color color)
    {
        if (accent != null) accent.color = color;
        if (iconBackground != null) iconBackground.color = Color.Lerp(iconBackgroundColor, color, iconTint);
    }

    private Color UrgencyColor(float remaining)
    {
        if (remaining > 0.5f) return Color.Lerp(warningColor, normalColor, (remaining - 0.5f) * 2f);
        return Color.Lerp(urgentColor, warningColor, remaining * 2f);
    }

    private void HandleActiveChanged(bool active)
    {
        if (active) return;

        Action<TaskEntryView> finished = onFinished;
        Unbind();
        finished?.Invoke(this);
    }
}
