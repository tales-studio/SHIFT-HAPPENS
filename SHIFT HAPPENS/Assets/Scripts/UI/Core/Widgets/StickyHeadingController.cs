using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.UI
{
    public sealed class StickyHeadingController
    {
        private struct Entry
        {
            public RectTransform Row;
            public RectTransform Heading;
            public float Height;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private float lastScroll = float.NaN;

        public void Add(RectTransform row, RectTransform heading, float height)
        {
            if (row == null || heading == null) return;

            entries.Add(new Entry { Row = row, Heading = heading, Height = height });
            lastScroll = float.NaN;
        }

        public void Clear()
        {
            entries.Clear();
            lastScroll = float.NaN;
        }

        public void Update(float scrollY, float edgePadding, bool force = false)
        {
            if (entries.Count == 0) return;
            if (!force && Mathf.Approximately(scrollY, lastScroll)) return;

            lastScroll = scrollY;

            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                if (entry.Row == null || entry.Heading == null) continue;

                float rowTop = -entry.Row.anchoredPosition.y;
                float maxOffset = Mathf.Max(0f, entry.Row.rect.height - entry.Height);
                float offset = Mathf.Clamp(scrollY + edgePadding - rowTop, 0f, maxOffset);
                float targetY = -offset;

                if (!Mathf.Approximately(entry.Heading.anchoredPosition.y, targetY))
                    entry.Heading.anchoredPosition = new Vector2(0f, targetY);
            }
        }
    }
}
