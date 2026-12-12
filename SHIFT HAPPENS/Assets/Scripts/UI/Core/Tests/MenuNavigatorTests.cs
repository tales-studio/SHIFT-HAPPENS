using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI.Tests
{
    public class MenuNavigatorTests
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
        public void PushAndPop_ExclusiveScreens_ToggleVisibilityAndDepth()
        {
            MenuNavigator nav = CreateNavigator(out Transform root);
            UIScreen first = CreateScreen(root, "First");
            UIScreen second = CreateScreen(root, "Second");

            nav.Push(first);
            Assert.AreEqual(1, nav.Depth);
            Assert.AreSame(first, nav.Current);
            Assert.IsTrue(first.IsVisible);

            nav.Push(second);
            Assert.AreEqual(2, nav.Depth);
            Assert.AreSame(second, nav.Current);
            Assert.IsFalse(first.IsVisible);
            Assert.IsTrue(second.IsVisible);

            Assert.IsTrue(nav.Pop());
            Assert.AreEqual(1, nav.Depth);
            Assert.AreSame(first, nav.Current);
            Assert.IsTrue(first.IsVisible);
            Assert.IsFalse(second.IsVisible);

            Assert.IsFalse(nav.Pop());
        }

        [Test]
        public void PushAndPop_ModalScreen_KeepsUnderlyingVisibleAndManagesFocus()
        {
            MenuNavigator nav = CreateNavigator(out Transform root);
            UIScreen baseScreen = CreateScreen(root, "Base", ScreenPresentationMode.Exclusive, withCanvas: true);
            UIScreen modal = CreateScreen(root, "ConfirmModal", ScreenPresentationMode.Modal, withCanvas: true);

            nav.Push(baseScreen);
            Assert.IsTrue(baseScreen.IsVisible);
            Assert.IsTrue(baseScreen.IsFocused);

            nav.Push(modal);
            Assert.IsTrue(baseScreen.IsVisible);
            Assert.IsFalse(baseScreen.IsFocused);
            Assert.IsTrue(modal.IsVisible);
            Assert.IsTrue(modal.IsFocused);

            Assert.IsTrue(nav.Pop());
            Assert.IsFalse(modal.IsVisible);
            Assert.IsTrue(baseScreen.IsVisible);
            Assert.IsTrue(baseScreen.IsFocused);
        }

        [Test]
        public void CanvasToggleVisibility_DisablesCanvasWithoutDeactivatingGameObject()
        {
            MenuNavigator nav = CreateNavigator(out Transform root);
            UIScreen screen = CreateScreen(root, "CanvasScreen", ScreenPresentationMode.Exclusive, ScreenVisibilityMode.CanvasToggle, withCanvas: true);
            Canvas canvas = screen.GetComponent<Canvas>();

            nav.Push(screen);
            Assert.IsTrue(screen.gameObject.activeSelf);
            Assert.IsTrue(canvas.enabled);

            nav.CloseAll();
            Assert.IsTrue(screen.gameObject.activeSelf);
            Assert.IsFalse(canvas.enabled);
        }

        [Test]
        public void TryHandleBack_RespectsBlockersAndLifoBackHandlers()
        {
            MenuNavigator nav = CreateNavigator(out Transform root);
            UIScreen first = CreateScreen(root, "First");
            UIScreen second = CreateScreen(root, "Second");
            nav.Push(first);
            nav.Push(second);

            object blocker = new object();
            nav.BlockBack(blocker);
            Assert.IsTrue(nav.TryHandleBack());
            Assert.AreSame(second, nav.Current);

            nav.UnblockBack(blocker);

            int handledBy = 0;
            FakeBackHandler lower = new FakeBackHandler(() => { handledBy = 1; return true; });
            FakeBackHandler upper = new FakeBackHandler(() => { handledBy = 2; return true; });
            nav.PushBackHandler(lower);
            nav.PushBackHandler(upper);

            Assert.IsTrue(nav.TryHandleBack());
            Assert.AreEqual(2, handledBy);
            Assert.AreSame(second, nav.Current);

            nav.RemoveBackHandler(upper);
            Assert.IsTrue(nav.TryHandleBack());
            Assert.AreEqual(1, handledBy);

            nav.RemoveBackHandler(lower);
            Assert.IsTrue(nav.TryHandleBack());
            Assert.AreSame(first, nav.Current);
        }

        [Test]
        public void CloseAll_HidesStackedModalsAndRaisesStackEmptied()
        {
            MenuNavigator nav = CreateNavigator(out Transform root);
            UIScreen baseScreen = CreateScreen(root, "Base", ScreenPresentationMode.Exclusive, withCanvas: true);
            UIScreen modal = CreateScreen(root, "Modal", ScreenPresentationMode.Modal, withCanvas: true);

            bool emptied = false;
            nav.StackEmptied += () => emptied = true;

            nav.Push(baseScreen);
            nav.Push(modal);
            nav.CloseAll();

            Assert.AreEqual(0, nav.Depth);
            Assert.IsNull(nav.Current);
            Assert.IsFalse(baseScreen.IsVisible);
            Assert.IsFalse(modal.IsVisible);
            Assert.IsTrue(emptied);
        }

        [Test]
        public void SuspendAndResume_TogglesInteractabilityWithReferenceCounting()
        {
            MenuNavigator nav = CreateNavigator(out Transform root);
            object firstSource = new object();
            object secondSource = new object();

            Assert.IsFalse(nav.IsSuspended);

            nav.Suspend(firstSource);
            Assert.IsTrue(nav.IsSuspended);
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            Assert.IsNotNull(group);
            Assert.IsFalse(group.interactable);
            Assert.IsFalse(group.blocksRaycasts);

            nav.Suspend(secondSource);
            nav.Resume(firstSource);
            Assert.IsTrue(nav.IsSuspended);
            Assert.IsFalse(group.interactable);

            nav.Resume(secondSource);
            Assert.IsFalse(nav.IsSuspended);
            Assert.IsTrue(group.interactable);
            Assert.IsTrue(group.blocksRaycasts);
        }

        private MenuNavigator CreateNavigator(out Transform root)
        {
            GameObject go = new GameObject("Navigator");
            created.Add(go);
            root = go.transform;
            return go.AddComponent<MenuNavigator>();
        }

        private UIScreen CreateScreen(
            Transform parent,
            string name,
            ScreenPresentationMode presentation = ScreenPresentationMode.Exclusive,
            ScreenVisibilityMode visibility = ScreenVisibilityMode.SetActive,
            bool withCanvas = false)
        {
            GameObject go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            created.Add(go);

            if (withCanvas)
            {
                go.AddComponent<Canvas>();
                go.AddComponent<GraphicRaycaster>();
            }

            UIScreen screen = go.AddComponent<UIScreen>();
            SerializedObject serialized = new SerializedObject(screen);
            serialized.FindProperty("presentationMode").enumValueIndex = (int)presentation;
            serialized.FindProperty("visibilityMode").enumValueIndex = (int)visibility;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            go.SetActive(true);
            return screen;
        }

        private sealed class FakeBackHandler : IBackHandler
        {
            private readonly System.Func<bool> onBack;

            public FakeBackHandler(System.Func<bool> onBack) => this.onBack = onBack;

            public bool HandleBack() => onBack();
        }
    }
}
