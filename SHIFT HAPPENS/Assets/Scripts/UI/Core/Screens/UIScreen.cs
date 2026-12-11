using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    public enum ScreenPresentationMode
    {
        Exclusive,
        Modal
    }

    public enum ScreenVisibilityMode
    {
        SetActive,
        CanvasToggle
    }

    [DisallowMultipleComponent]
    public class UIScreen : MonoBehaviour
    {
        [SerializeField] private Selectable firstSelected;
        [SerializeField] private ScreenPresentationMode presentationMode = ScreenPresentationMode.Exclusive;
        [SerializeField] private ScreenVisibilityMode visibilityMode = ScreenVisibilityMode.SetActive;

        private GameObject lastSelected;
        private Canvas ownCanvas;
        private GraphicRaycaster ownRaycaster;
        private CanvasGroup ownGroup;
        private IUITransition transition;
        private TweenHandle transitionTween;
        private Action onHideComplete;
        private bool initialized;
        private bool isVisible;
        private bool isFocused;

        public ScreenPresentationMode PresentationMode => presentationMode;
        public ScreenVisibilityMode VisibilityMode => visibilityMode;
        public bool IsVisible => isVisible;
        public bool IsFocused => isFocused;

        public event Action Shown;
        public event Action Hidden;
        public event Action Focused;
        public event Action Blurred;

        public virtual void Show(bool selectDefault) => Show(selectDefault, false);

        public virtual void Show(bool selectDefault, bool instant)
        {
            EnsureReady();
            transitionTween.Cancel();

            isVisible = true;
            isFocused = true;
            ApplyVisible(true);
            SetInteractable(true);

            if (!instant && transition != null) transitionTween = transition.PlayShow();
            else transition?.SnapShown();

            if (selectDefault) SelectDefault();

            OnShow();
            Shown?.Invoke();
            OnFocus();
            Focused?.Invoke();
        }

        public virtual void Hide() => Hide(false);

        public virtual void Hide(bool instant)
        {
            EnsureReady();
            transitionTween.Cancel();
            CaptureAndClearSelection();

            bool wasVisible = isVisible;
            bool wasFocused = isFocused;
            isVisible = false;
            isFocused = false;
            SetInteractable(false);

            if (wasFocused)
            {
                OnBlur();
                Blurred?.Invoke();
            }

            if (wasVisible)
            {
                OnHide();
                Hidden?.Invoke();
            }

            if (!instant && transition != null && gameObject.activeInHierarchy)
            {
                transitionTween = transition.PlayHide(onHideComplete);
                return;
            }

            transition?.SnapHidden();
            ApplyVisible(false);
        }

        public virtual void SetFocused(bool focused, bool selectDefault = false)
        {
            EnsureReady();
            if (!isVisible || isFocused == focused) return;

            isFocused = focused;
            if (!focused)
            {
                CaptureAndClearSelection();
                SetInteractable(false);
                OnBlur();
                Blurred?.Invoke();
                return;
            }

            SetInteractable(true);
            if (selectDefault) SelectDefault();
            OnFocus();
            Focused?.Invoke();
        }

        public void ForgetSelection()
        {
            lastSelected = null;
        }

        public void SelectDefault()
        {
            GameObject target = lastSelected;
            if (target == null && firstSelected != null) target = firstSelected.gameObject;

            if (EventSystem.current != null && target != null)
                EventSystem.current.SetSelectedGameObject(target);
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
        protected virtual void OnFocus() { }
        protected virtual void OnBlur() { }

        private void EnsureReady()
        {
            if (initialized) return;

            initialized = true;
            ownCanvas = GetComponent<Canvas>();
            ownRaycaster = GetComponent<GraphicRaycaster>();
            ownGroup = GetComponent<CanvasGroup>();
            transition = GetComponent<IUITransition>();
            onHideComplete = HandleHideComplete;
        }

        private void HandleHideComplete()
        {
            if (!isVisible) ApplyVisible(false);
        }

        private void ApplyVisible(bool visible)
        {
            if (visibilityMode == ScreenVisibilityMode.CanvasToggle && ownCanvas != null)
            {
                if (!gameObject.activeSelf) gameObject.SetActive(true);
                ownCanvas.enabled = visible;
                if (ownRaycaster != null) ownRaycaster.enabled = visible && isFocused;
                return;
            }

            gameObject.SetActive(visible);
        }

        private void SetInteractable(bool interactable)
        {
            if (ownGroup != null)
            {
                ownGroup.interactable = interactable;
                ownGroup.blocksRaycasts = interactable;
            }

            if (ownRaycaster != null) ownRaycaster.enabled = interactable && isVisible;
        }

        private void CaptureAndClearSelection()
        {
            EventSystem eventSystem = EventSystem.current;
            GameObject selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;

            if (selected != null && selected.transform.IsChildOf(transform))
            {
                lastSelected = selected;
                eventSystem.SetSelectedGameObject(null);
            }
        }
    }
}
