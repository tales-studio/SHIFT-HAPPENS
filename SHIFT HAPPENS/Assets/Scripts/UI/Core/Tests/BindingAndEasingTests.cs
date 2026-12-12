using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ShiftHappens.UI.Tests
{
    public class BindingAndEasingTests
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
        public void ObservableValue_NotifiesOnlyOnActualChange()
        {
            ObservableValue<int> counter = new ObservableValue<int>(5);
            int calls = 0;
            int latest = -1;

            counter.Subscribe(value => { calls++; latest = value; }, notifyImmediately: true);
            Assert.AreEqual(1, calls);
            Assert.AreEqual(5, latest);

            Assert.IsFalse(counter.Set(5));
            Assert.AreEqual(1, calls);

            Assert.IsTrue(counter.Set(10));
            Assert.AreEqual(2, calls);
            Assert.AreEqual(10, latest);

            counter.SetWithoutNotify(20);
            Assert.AreEqual(2, calls);
            Assert.AreEqual(20, counter.Value);
        }

        [Test]
        public void UIPool_ReusesReleasedItemsAndTogglesActiveState()
        {
            GameObject container = new GameObject("PoolContainer");
            created.Add(container);

            GameObject templateObj = new GameObject("Template", typeof(RectTransform));
            templateObj.transform.SetParent(container.transform, false);
            templateObj.SetActive(false);

            int releasedCount = 0;
            UIPool<RectTransform> pool = new UIPool<RectTransform>(
                (RectTransform)templateObj.transform,
                container.transform,
                onRelease: _ => releasedCount++);

            RectTransform first = pool.Get();
            Assert.IsTrue(first.gameObject.activeSelf);
            Assert.AreEqual(1, pool.CountActive);

            pool.Release(first);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.AreEqual(1, releasedCount);
            Assert.AreEqual(0, pool.CountActive);
            Assert.AreEqual(1, pool.CountInactive);

            RectTransform reused = pool.Get();
            Assert.AreSame(first, reused);
            Assert.IsTrue(reused.gameObject.activeSelf);
            Assert.AreEqual(1, pool.CountAll);
        }

        [Test]
        public void UIEasing_AllCurvesStartAtZeroAndEndAtOne()
        {
            UIEase[] all = (UIEase[])System.Enum.GetValues(typeof(UIEase));
            foreach (UIEase ease in all)
            {
                Assert.AreEqual(0f, UIEasing.Evaluate(ease, 0f), 0.0001f, $"{ease} at t=0");
                Assert.AreEqual(1f, UIEasing.Evaluate(ease, 1f), 0.0001f, $"{ease} at t=1");
            }
        }

        [Test]
        public void UITween_ShakeAngleStartsAndEndsAtZero()
        {
            Assert.AreEqual(0f, UITween.ShakeAngle(0f, 4, 12f), 0.0001f);
            Assert.AreEqual(0f, UITween.ShakeAngle(1f, 4, 12f), 0.0001f);
        }
    }
}
