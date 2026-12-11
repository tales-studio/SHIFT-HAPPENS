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
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color urgentColor = new Color(0.9f, 0.2f, 0.2f);

    private TaskLogic task;
    private Action<TaskEntryView> onFinished;
    private float shownRemaining = -1f;
    private bool hasExpiration;
    private bool boundTranslations;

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
        if (timeLabel != null) timeLabel.text = createdAt;
        if (timeBar != null && timeBar.parent != null) timeBar.parent.gameObject.SetActive(hasExpiration);
        UIFillHelper.ConfigureHorizontalFill(timeBarImage);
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

    private void HandleTranslationsChanged()
    {
        if (task == null) return;

        ShowName();
        PlaceDot();
    }

    private void PlaceDot()
    {
        if (newDot == null) return;

        float reserved = IsNew ? newDot.rect.width + dotGap : 0f;
        label.margin = new Vector4(0f, 0f, reserved, 0f);

        float available = label.rectTransform.rect.width - reserved;
        float textWidth = Mathf.Min(label.GetPreferredValues(label.text).x, available);
        newDot.anchoredPosition = new Vector2(textWidth + dotGap, 0f);
    }

    private void UpdateTimeBar()
    {
        if (task == null || timeBarImage == null) return;

        float remaining = task.NormalizedTime;
        if (Mathf.Approximately(remaining, shownRemaining)) return;

        shownRemaining = remaining;
        timeBarImage.fillAmount = remaining;
        timeBarImage.color = Color.Lerp(urgentColor, normalColor, remaining);
    }

    private void HandleActiveChanged(bool active)
    {
        if (active) return;

        Action<TaskEntryView> finished = onFinished;
        Unbind();
        finished?.Invoke(this);
    }
}
