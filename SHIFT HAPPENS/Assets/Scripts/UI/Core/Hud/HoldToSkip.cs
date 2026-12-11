using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class HoldToSkip : MonoBehaviour
    {
        [SerializeField] private Image fill;
        [SerializeField] private InputActionReference skipAction;
        [SerializeField] private InputActionReference pointerPressAction;
        [SerializeField] private InputActionReference pointerPositionAction;

        private CanvasGroup group;
        private Canvas rootCanvas;
        private Action onSkip;
        private float holdDuration;
        private float held;
        private bool active;

        private void Awake()
        {
            if (!active) Hide();
        }

        private void EnsureReady()
        {
            if (group != null) return;

            group = GetComponent<CanvasGroup>();
            CacheRootCanvas();
            ConfigureFill();
        }

        private void ConfigureFill()
        {
            if (fill == null) return;

            RectTransform rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            UIFillHelper.ConfigureHorizontalFill(fill);
        }

        private void CacheRootCanvas()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) rootCanvas = canvas.rootCanvas;
        }

        private Camera ResolveEventCamera()
        {
            if (rootCanvas == null) CacheRootCanvas();
            if (rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;

            return rootCanvas.worldCamera;
        }

        public void Show(float duration, Action skip)
        {
            EnsureReady();
            holdDuration = Mathf.Max(0f, duration);
            onSkip = skip;
            held = 0f;
            active = true;

            SetProgress(0f);
            group.alpha = 1f;
        }

        public void Hide()
        {
            EnsureReady();
            active = false;
            onSkip = null;
            held = 0f;

            SetProgress(0f);
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        private void Update()
        {
            if (!active) return;

            bool pressed = IsSkipHeld() || IsPointerHeld();

            held = pressed ? held + Time.unscaledDeltaTime : 0f;
            SetProgress(holdDuration > 0f ? Mathf.Clamp01(held / holdDuration) : 0f);

            if (!pressed || held < holdDuration) return;

            Action skip = onSkip;
            Hide();
            skip?.Invoke();
        }

        private bool IsSkipHeld() => IsActionHeld(skipAction);

        private bool IsPointerHeld()
        {
            if (!IsActionHeld(pointerPressAction) || !TryReadPointerPosition(out Vector2 position)) return false;

            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, position, ResolveEventCamera());
        }

        private static bool IsActionHeld(InputActionReference reference)
        {
            InputAction action = reference != null ? reference.action : null;
            return action != null && action.enabled && action.IsPressed();
        }

        private bool TryReadPointerPosition(out Vector2 position)
        {
            InputAction action = pointerPositionAction != null ? pointerPositionAction.action : null;
            if (action == null || !action.enabled)
            {
                position = default;
                return false;
            }

            position = action.ReadValue<Vector2>();
            return true;
        }

        private void SetProgress(float progress)
        {
            if (fill == null) return;

            if (!Mathf.Approximately(fill.fillAmount, progress))
                fill.fillAmount = progress;
        }
    }
}
