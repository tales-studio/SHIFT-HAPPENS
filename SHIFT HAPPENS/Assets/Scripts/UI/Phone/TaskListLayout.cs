using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TaskListLayout
{
    private struct Row
    {
        public RectTransform Rect;
        public float Height;
        public float X;
        public float Gap;
    }

    [SerializeField, Min(0f)] private float floorHeaderHeight = 46f;
    [SerializeField, Min(0f)] private float floorGap = 20f;
    [SerializeField, Min(0f)] private float headerHeight = 44f;
    [SerializeField, Min(0f)] private float entryHeight = 86f;
    [SerializeField] private GameObject scrollBar;
    [SerializeField] private RectTransform scrollThumb;

    private readonly List<Row> rows = new List<Row>();
    private float top;
    private float headerX;
    private float entryX;
    private int scrollIndex;

    public void SetOrigin(float rowTop, float headerLeft, float entryLeft)
    {
        top = rowTop;
        headerX = headerLeft;
        entryX = entryLeft;
    }

    public void Clear() => rows.Clear();

    public void AddFloorHeader(RectTransform rect) => rows.Add(new Row { Rect = rect, Height = floorHeaderHeight, X = headerX, Gap = floorGap });

    public void AddRoomHeader(RectTransform rect) => rows.Add(new Row { Rect = rect, Height = headerHeight, X = headerX });

    public void AddEntry(RectTransform rect) => rows.Add(new Row { Rect = rect, Height = entryHeight, X = entryX });

    public void Scroll(int steps) => scrollIndex += steps;

    public void ResetScroll() => scrollIndex = 0;

    public void Apply(float viewHeight)
    {
        float available = viewHeight + top;
        int maxScroll = MaxScrollIndex(available);
        scrollIndex = Mathf.Clamp(scrollIndex, 0, maxScroll);

        float offset = 0f;
        float hiddenAbove = 0f;
        float total = 0f;
        bool full = false;
        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            float gap = i > scrollIndex ? row.Gap : 0f;
            total += row.Height + (i > 0 ? row.Gap : 0f);
            if (i < scrollIndex) hiddenAbove += row.Height + (i > 0 ? row.Gap : 0f);
            if (i >= scrollIndex && !full && offset + gap + row.Height > available) full = true;

            bool visible = i >= scrollIndex && !full;
            row.Rect.gameObject.SetActive(visible);
            if (!visible) continue;

            offset += gap;
            row.Rect.anchoredPosition = new Vector2(row.X, top - offset);
            offset += row.Height;
        }

        UpdateScrollBar(maxScroll > 0, hiddenAbove, offset, total);
    }

    private void UpdateScrollBar(bool scrollable, float hiddenAbove, float shown, float total)
    {
        if (scrollBar != null) scrollBar.SetActive(scrollable);
        if (!scrollable || scrollThumb == null) return;

        float start = hiddenAbove / total;
        float end = (hiddenAbove + shown) / total;
        scrollThumb.anchorMin = new Vector2(0f, 1f - end);
        scrollThumb.anchorMax = new Vector2(1f, 1f - start);
        scrollThumb.offsetMin = Vector2.zero;
        scrollThumb.offsetMax = Vector2.zero;
    }

    private int MaxScrollIndex(float available)
    {
        float used = 0f;
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            used += rows[i].Height;
            if (used > available) return i + 1;
            used += rows[i].Gap;
        }

        return 0;
    }
}
