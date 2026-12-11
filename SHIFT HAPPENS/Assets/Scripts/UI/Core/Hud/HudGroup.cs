using System;
using UnityEngine;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class HudGroup : MonoBehaviour
    {
        [SerializeField] private HudChannel channel;
        [SerializeField, Min(0f)] private float fadeDuration = 0.4f;
        [SerializeField] private bool startHidden;

        private CanvasGroup group;
        private TweenHandle fadeTween;
        private Action onFadeComplete;
        private float pendingTarget;

        public HudChannel Channel => channel;
        public bool IsVisible { get; private set; } = true;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            onFadeComplete = HandleFadeComplete;
            SetVisible(!startHidden, true);

            if (channel != null) channel.VisibilityRequested += SetVisible;
        }

        private void OnDestroy()
        {
            fadeTween.Cancel();
            if (channel != null) channel.VisibilityRequested -= SetVisible;
        }

        private void OnDisable()
        {
            if (!fadeTween.IsActive) return;

            fadeTween.Cancel();
            ApplyAlpha(IsVisible ? 1f : 0f);
        }

        public void Show(bool instant = false) => SetVisible(true, instant);

        public void Hide(bool instant = false) => SetVisible(false, instant);

        public void SetVisible(bool visible, bool instant = false)
        {
            IsVisible = visible;
            fadeTween.Cancel();

            float target = visible ? 1f : 0f;

            if (instant || fadeDuration <= 0f || !isActiveAndEnabled)
            {
                ApplyAlpha(target);
                return;
            }

            group.interactable = false;
            group.blocksRaycasts = false;
            pendingTarget = target;
            fadeTween = UITween.Fade(group, target, fadeDuration, onComplete: onFadeComplete);
        }

        private void HandleFadeComplete()
        {
            ApplyAlpha(pendingTarget);
        }

        private void ApplyAlpha(float alpha)
        {
            group.alpha = alpha;
            bool visible = alpha > 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }
    }
}
