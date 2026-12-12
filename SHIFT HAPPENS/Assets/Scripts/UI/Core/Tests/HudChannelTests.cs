using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ShiftHappens.UI.Tests
{
    public class HudChannelTests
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
        public void Channel_ControlsMultipleSubscribedHudGroups()
        {
            HudChannel channel = ScriptableObject.CreateInstance<HudChannel>();
            created.Add(channel);

            HudGroup groupA = CreateHudGroup("GroupA", channel, startHidden: false);
            HudGroup groupB = CreateHudGroup("GroupB", channel, startHidden: false);

            channel.Hide(instant: true);
            Assert.IsFalse(groupA.IsVisible);
            Assert.IsFalse(groupB.IsVisible);
            Assert.AreEqual(0f, groupA.GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(0f, groupB.GetComponent<CanvasGroup>().alpha);

            channel.Show(instant: true);
            Assert.IsTrue(groupA.IsVisible);
            Assert.IsTrue(groupB.IsVisible);
            Assert.AreEqual(1f, groupA.GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(1f, groupB.GetComponent<CanvasGroup>().alpha);
        }

        [Test]
        public void HudGroup_RespectsStartHiddenAndUnsubscribesOnDestroy()
        {
            HudChannel channel = ScriptableObject.CreateInstance<HudChannel>();
            created.Add(channel);

            HudGroup group = CreateHudGroup("HiddenGroup", channel, startHidden: true);
            Assert.IsFalse(group.IsVisible);
            Assert.AreEqual(0f, group.GetComponent<CanvasGroup>().alpha);

            group.Unbind();
            Object.DestroyImmediate(group.gameObject);
            Assert.DoesNotThrow(() => channel.Show(instant: true));
        }

        private HudGroup CreateHudGroup(string name, HudChannel channel, bool startHidden)
        {
            GameObject go = new GameObject(name);
            go.SetActive(false);
            created.Add(go);

            HudGroup group = go.AddComponent<HudGroup>();
            SerializedObject serialized = new SerializedObject(group);
            serialized.FindProperty("channel").objectReferenceValue = channel;
            serialized.FindProperty("startHidden").boolValue = startHidden;
            serialized.FindProperty("fadeDuration").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            go.SetActive(true);
            group.Initialize();
            return group;
        }
    }
}
