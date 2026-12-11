using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ShiftHappens.UI.Tests
{
    public class StickyHeadingControllerTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }

            created.Clear();
        }

        [Test]
        public void Update_ClampsHeadingWithinRowBounds()
        {
            RectTransform row = CreateRect("Row", new Vector2(0f, -100f), new Vector2(400f, 300f));
            RectTransform heading = CreateRect("Heading", Vector2.zero, new Vector2(200f, 50f));

            StickyHeadingController controller = new StickyHeadingController();
            controller.Add(row, heading, 50f);

            // Above row top -> clamped to 0
            controller.Update(scrollY: 50f, edgePadding: 0f);
            Assert.AreEqual(0f, heading.anchoredPosition.y, 0.001f);

            // Inside row -> follows scroll
            controller.Update(scrollY: 180f, edgePadding: 20f);
            Assert.AreEqual(-100f, heading.anchoredPosition.y, 0.001f);

            // Past row bottom -> clamped to -(rowHeight - headingHeight) = -250
            controller.Update(scrollY: 600f, edgePadding: 0f);
            Assert.AreEqual(-250f, heading.anchoredPosition.y, 0.001f);
        }

        [Test]
        public void Update_SkipsWhenScrollUnchangedUnlessForced()
        {
            RectTransform row = CreateRect("Row", new Vector2(0f, -100f), new Vector2(400f, 300f));
            RectTransform heading = CreateRect("Heading", Vector2.zero, new Vector2(200f, 50f));

            StickyHeadingController controller = new StickyHeadingController();
            controller.Add(row, heading, 50f);

            controller.Update(scrollY: 150f, edgePadding: 0f);
            Assert.AreEqual(-50f, heading.anchoredPosition.y, 0.001f);

            heading.anchoredPosition = new Vector2(0f, -999f);
            controller.Update(scrollY: 150f, edgePadding: 0f, force: false);
            Assert.AreEqual(-999f, heading.anchoredPosition.y, 0.001f);

            controller.Update(scrollY: 150f, edgePadding: 0f, force: true);
            Assert.AreEqual(-50f, heading.anchoredPosition.y, 0.001f);
        }

        private RectTransform CreateRect(string name, Vector2 anchoredPosition, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            created.Add(go);

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            return rect;
        }
    }
}
