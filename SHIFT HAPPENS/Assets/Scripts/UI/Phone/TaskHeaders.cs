using TMPro;
using UnityEngine;

public class TaskFloorHeader
{
    private readonly TMP_Text text;
    private readonly RectTransform leftDivider;
    private readonly RectTransform rightDivider;
    private readonly float dividerSpacing;
    private readonly float dividerThickness;

    public TaskFloorHeader(TMP_Text text, RectTransform leftDivider, RectTransform rightDivider, float dividerSpacing, float dividerThickness)
    {
        this.text = text;
        this.leftDivider = leftDivider;
        this.rightDivider = rightDivider;
        this.dividerSpacing = dividerSpacing;
        this.dividerThickness = dividerThickness;
    }

    public RectTransform Rect => text.rectTransform;

    public void SetTitle(string title) => text.text = title;

    public void PlaceDividers()
    {
        float halfGap = text.preferredWidth * 0.5f + dividerSpacing;
        float halfThickness = dividerThickness * 0.5f;

        leftDivider.offsetMin = new Vector2(0f, -halfThickness);
        leftDivider.offsetMax = new Vector2(-halfGap, halfThickness);

        rightDivider.offsetMin = new Vector2(halfGap, -halfThickness);
        rightDivider.offsetMax = new Vector2(0f, halfThickness);
    }

    public void SetActive(bool active)
    {
        if (text != null) text.gameObject.SetActive(active);
    }

    public void Destroy()
    {
        if (text != null) Object.Destroy(text.gameObject);
    }
}

public class TaskRoomHeader
{
    private readonly TMP_Text text;
    private readonly RectTransform badge;
    private readonly TMP_Text count;
    private readonly float badgeSpacing;

    public TaskRoomHeader(TMP_Text text, RectTransform badge, TMP_Text count, float badgeSpacing)
    {
        this.text = text;
        this.badge = badge;
        this.count = count;
        this.badgeSpacing = badgeSpacing;
    }

    public RectTransform Rect => text.rectTransform;

    public void SetTitle(string title) => text.text = title;

    public void SetCount(int value) => count.SetText("{0}", value);

    public void PlaceBadge() => badge.anchoredPosition = new Vector2(text.preferredWidth + badgeSpacing, 0f);

    public void SetActive(bool active)
    {
        if (text != null) text.gameObject.SetActive(active);
    }

    public void Destroy()
    {
        if (text != null) Object.Destroy(text.gameObject);
    }
}
