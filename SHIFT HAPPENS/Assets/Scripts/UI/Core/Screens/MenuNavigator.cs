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
        private InputSystemUIInputModule module;
        private bool usingPointer;
        private bool initialized;

        public UIScreen Current => stack.Count > 0 ? stack.Peek() : null;
        public int Depth => stack.Count;
        public bool IsBackBlocked => backBlockers.Count > 0;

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
                screen.Hide();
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

            if (Current != null) Current.Hide();
            stack.Push(screen);
            screen.Show(!usingPointer);
        }

        public void BlockBack(object source)
        {
            if (source != null) backBlockers.Add(source);
        }

        public void UnblockBack(object source)
        {
            if (source != null) backBlockers.Remove(source);
        }

        public bool Pop()
        {
            if (stack.Count <= 1) return false;

            stack.Pop().Hide();
            Current.Show(!usingPointer);
            return true;
        }

        public void CloseAll()
        {
            if (Current != null) Current.Hide();

            foreach (UIScreen screen in stack)
                screen.ForgetSelection();

            stack.Clear();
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
            usingPointer = false;

            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && Current != null)
                Current.SelectDefault();
        }

        private void HandleCancel(InputAction.CallbackContext context)
        {
            if (IsBackBlocked) return;

            usingPointer = false;
            Pop();
        }

        private static void Subscribe(InputActionReference reference, System.Action<InputAction.CallbackContext> handler)
        {
            if (reference != null && reference.action != null) reference.action.performed += handler;
        }

        private static void Unsubscribe(InputActionReference reference, System.Action<InputAction.CallbackContext> handler)
        {
            if (reference != null && reference.action != null) reference.action.performed -= handler;
        }
    }
}
