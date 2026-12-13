using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    public class MenuNavigator : MonoBehaviour
    {
        [SerializeField] private UIScreen firstScreen;
        [SerializeField] private bool backOnCancel = true;

        private readonly Stack<UIScreen> stack = new Stack<UIScreen>();
        private readonly HashSet<object> backBlockers = new HashSet<object>();
        private readonly HashSet<object> suspendSources = new HashSet<object>();
        private readonly List<IBackHandler> backHandlers = new List<IBackHandler>();
        private InputSystemUIInputModule module;
        private CanvasGroup suspendGroup;
        private bool savedInteractable;
        private bool savedBlocksRaycasts;
        private bool usingPointer;
        private bool selectDefaultPending;
        private bool initialized;

        public UIScreen Current => stack.Count > 0 ? stack.Peek() : null;
        public int Depth => stack.Count;
        public bool IsBackBlocked => backBlockers.Count > 0;
        public bool IsSuspended => suspendSources.Count > 0;

        public event Action<UIScreen> ScreenOpened;
        public event Action<UIScreen> ScreenClosed;
        public event Action StackEmptied;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void Start()
        {
            SubscribeToInput();
            usingPointer = module == null || HasPointer(module);

            if (stack.Count == 0 && firstScreen != null) Push(firstScreen);
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            foreach (UIScreen screen in GetComponentsInChildren<UIScreen>(true))
                screen.Hide(true);
        }

        private static bool HasPointer(InputSystemUIInputModule inputModule)
        {
            InputActionReference point = inputModule.point;
            return point != null && point.action != null && point.action.controls.Count > 0;
        }

        private void OnDestroy()
        {
            if (module == null) return;

            Unsubscribe(module.point, HandlePoint);
            Unsubscribe(module.move, HandleMove);
            Unsubscribe(module.cancel, HandleCancel);
        }

        public void Push(UIScreen screen)
        {
            EnsureInitialized();
            if (screen == null || screen == Current) return;

            if (Current != null)
            {
                if (screen.PresentationMode == ScreenPresentationMode.Modal) Current.SetFocused(false);
                else Current.Hide();
            }

            stack.Push(screen);
            screen.Show(!usingPointer);
            ScreenOpened?.Invoke(screen);
        }

        public void BlockBack(object source)
        {
            if (source != null) backBlockers.Add(source);
        }

        public void UnblockBack(object source)
        {
            if (source != null) backBlockers.Remove(source);
        }

        public void Suspend(object source)
        {
            if (source == null) return;

            bool wasSuspended = IsSuspended;
            if (!suspendSources.Add(source) || wasSuspended) return;

            if (!TryGetComponent(out suspendGroup))
                suspendGroup = gameObject.AddComponent<CanvasGroup>();

            savedInteractable = suspendGroup.interactable;
            savedBlocksRaycasts = suspendGroup.blocksRaycasts;
            suspendGroup.interactable = false;
            suspendGroup.blocksRaycasts = false;
        }

        public void Resume(object source)
        {
            if (source == null || !suspendSources.Remove(source) || IsSuspended) return;

            if (suspendGroup != null)
            {
                suspendGroup.interactable = savedInteractable;
                suspendGroup.blocksRaycasts = savedBlocksRaycasts;
            }
        }

        public void PushBackHandler(IBackHandler handler)
        {
            if (handler == null) return;

            backHandlers.Remove(handler);
            backHandlers.Add(handler);
        }

        public void RemoveBackHandler(IBackHandler handler)
        {
            if (handler != null) backHandlers.Remove(handler);
        }

        public bool TryHandleBack()
        {
            if (IsBackBlocked) return true;

            for (int i = backHandlers.Count - 1; i >= 0; i--)
            {
                IBackHandler handler = backHandlers[i];
                if (handler == null)
                {
                    backHandlers.RemoveAt(i);
                    continue;
                }

                if (handler.HandleBack()) return true;
            }

            return Pop();
        }

        public bool Pop()
        {
            if (stack.Count <= 1) return false;

            UIScreen closed = stack.Pop();
            closed.Hide();

            if (closed.PresentationMode == ScreenPresentationMode.Modal) Current.SetFocused(true, !usingPointer);
            else Current.Show(!usingPointer);

            ScreenClosed?.Invoke(closed);
            return true;
        }

        public void CloseAll()
        {
            if (stack.Count == 0) return;

            foreach (UIScreen screen in stack)
            {
                if (screen.IsVisible) screen.Hide(true);
                screen.ForgetSelection();
            }

            stack.Clear();
            StackEmptied?.Invoke();
        }

        private void SubscribeToInput()
        {
            if (EventSystem.current == null) return;

            module = EventSystem.current.GetComponent<InputSystemUIInputModule>();
            if (module == null) return;

            Subscribe(module.point, HandlePoint);
            Subscribe(module.move, HandleMove);
            if (backOnCancel) Subscribe(module.cancel, HandleCancel);
        }

        private void HandlePoint(InputAction.CallbackContext context)
        {
            usingPointer = true;
        }

        private void HandleMove(InputAction.CallbackContext context)
        {
            if (IsSuspended) return;

            usingPointer = false;

            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && Current != null)
                selectDefaultPending = true;
        }

        private void LateUpdate()
        {
            if (!selectDefaultPending) return;
            selectDefaultPending = false;

            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && Current != null)
                Current.SelectDefault();
        }

        private void HandleCancel(InputAction.CallbackContext context)
        {
            if (IsSuspended) return;

            usingPointer = false;
            TryHandleBack();
        }

        private static void Subscribe(InputActionReference reference, Action<InputAction.CallbackContext> handler)
        {
            if (reference != null && reference.action != null) reference.action.performed += handler;
        }

        private static void Unsubscribe(InputActionReference reference, Action<InputAction.CallbackContext> handler)
        {
            if (reference != null && reference.action != null) reference.action.performed -= handler;
        }
    }
}
