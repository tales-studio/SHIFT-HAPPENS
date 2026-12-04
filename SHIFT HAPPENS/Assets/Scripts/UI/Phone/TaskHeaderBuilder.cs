using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[Serializable]
public class TaskHeaderBuilder
{
    [SerializeField] private TMP_Text template;

    [Header("Room")]
    [SerializeField] private Color roomHeaderColor = new Color(1f, 1f, 1f);
    [SerializeField] private Sprite countBadgeSprite;
    [SerializeField] private Color countBadgeColor = new Color(1f, 1f, 1f);
    [SerializeField] private Color countTextColor = new Color(0.18f, 0.173f, 0.212f);
    [SerializeField, Min(1f)] private float countBadgeSize = 28f;
    [SerializeField, Min(1f)] private float countFontSize = 18f;
    [SerializeField, Min(0f)] private float countBadgeSpacing = 10f;

    [Header("Floor")]
    [SerializeField] private Color floorHeaderColor = new Color(0.8f, 0.22f, 0.2f);
    [SerializeField, Min(1f)] private float floorHeaderFontSize = 23f;
    [SerializeField] private float floorHeaderSpacing = 10f;
    [SerializeField] private Color dividerColor = new Color(0.8f, 0.22f, 0.2f, 1f);
    [SerializeField, Min(1f)] private float dividerThickness = 2f;
    [SerializeField, Min(0f)] private float dividerSpacing = 14f;

    public RectTransform TemplateRect => template.rectTransform;

    public void HideTemplate() => template.gameObject.SetActive(false);

    public TaskFloorHeader CreateFloorHeader()
    {
        TMP_Text text = CreateText();
        text.color = floorHeaderColor;
        text.fontStyle = FontStyles.UpperCase | FontStyles.Bold;
        text.enableAutoSizing = false;
        text.fontSize = floorHeaderFontSize;
        text.characterSpacing = floorHeaderSpacing;
        text.horizontalAlignment = HorizontalAlignmentOptions.Center;

        RectTransform left = CreateDivider(text.rectTransform, 0f, 0.5f);
        RectTransform right = CreateDivider(text.rectTransform, 0.5f, 1f);
        return new TaskFloorHeader(text, left, right, dividerSpacing, dividerThickness);
    }

    public TaskRoomHeader CreateRoomHeader()
    {
        TMP_Text text = CreateText();
        text.color = roomHeaderColor;

        RectTransform badge = CreateBadge(text.rectTransform);
        TMP_Text count = CreateCount(badge, text);
        return new TaskRoomHeader(text, badge, count, countBadgeSpacing);
    }

    private TMP_Text CreateText()
    {
        TMP_Text text = Object.Instantiate(template, template.transform.parent);
        text.gameObject.SetActive(true);
        return text;
    }

    private RectTransform CreateBadge(RectTransform parent)
    {
        RectTransform rect = CreateImage("CountBadge", parent, countBadgeColor);
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(countBadgeSize, countBadgeSize);

        Image image = rect.GetComponent<Image>();
        image.sprite = countBadgeSprite;
        image.preserveAspect = true;
        return rect;
    }

    private TMP_Text CreateCount(RectTransform badge, TMP_Text header)
    {
        GameObject countObject = new GameObject("Count", typeof(RectTransform));
        RectTransform rect = (RectTransform)countObject.transform;
        rect.SetParent(badge, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI count = countObject.AddComponent<TextMeshProUGUI>();
        count.font = header.font;
        count.fontSharedMaterial = header.fontSharedMaterial;
        count.fontSize = countFontSize;
        count.fontStyle = FontStyles.Bold;
        count.color = countTextColor;
        count.alignment = TextAlignmentOptions.Center;
        count.textWrappingMode = TextWrappingModes.NoWrap;
        count.raycastTarget = false;
        return count;
    }

    private RectTransform CreateDivider(RectTransform parent, float anchorMinX, float anchorMaxX)
    {
        RectTransform rect = CreateImage("Divider", parent, dividerColor);
        rect.anchorMin = new Vector2(anchorMinX, 0.5f);
        rect.anchorMax = new Vector2(anchorMaxX, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        return rect;
    }

    private static RectTransform CreateImage(string name, RectTransform parent, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = (RectTransform)imageObject.transform;
        rect.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }
}
