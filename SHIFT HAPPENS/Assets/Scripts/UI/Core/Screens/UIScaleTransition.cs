using System;
using UnityEngine;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    public class UIScaleTransition : MonoBehaviour, IUITransition
    {
        [SerializeField] private Transform scaleTarget;
        [SerializeField, Min(0.01f)] private float hiddenScale = 0.92f;
        [SerializeField, Min(0f)] private float showDuration = 0.18f;
        [SerializeField, Min(0f)] private float hideDuration = 0.12f;
        [SerializeField] private UIEase showEase = UIEase.OutBack;
        [SerializeField] private UIEase hideEase = UIEase.InQuad;

        private CanvasGroup group;
        private Vector3 baseScale = Vector3.one;
        private bool baseScaleCaptured;
        private TweenHandle scaleTween;
        private TweenHandle fadeTween;

        private Transform Target => scaleTarget != null ? scaleTarget : transform;

        private void Awake()
        {
            EnsureReady();
        }

        private void OnDisable()
        {
            CancelTweens();
        }

        public TweenHandle PlayShow(Action onComplete = null)
        {
            EnsureReady();
            CancelTweens();

            Target.localScale = baseScale * hiddenScale;
            if (group != null)
            {
                group.alpha = 0f;
                fadeTween = UITween.Fade(group, 1f, showDuration, UIEase.OutQuad);
            }

            scaleTween = UITween.Scale(Target, baseScale.x, showDuration, showEase, onComplete: onComplete);
            return scaleTween;
        }

        public TweenHandle PlayHide(Action onComplete = null)
        {
            EnsureReady();
            CancelTweens();

            if (group != null) fadeTween = UITween.Fade(group, 0f, hideDuration, UIEase.InQuad);

            scaleTween = UITween.Scale(Target, baseScale.x * hiddenScale, hideDuration, hideEase, onComplete: onComplete);
            return scaleTween;
        }

        public void SnapShown()
        {
            EnsureReady();
            CancelTweens();

            Target.localScale = baseScale;
            if (group != null) group.alpha = 1f;
        }

        public void SnapHidden()
        {
            EnsureReady();
            CancelTweens();

            Target.localScale = baseScale * hiddenScale;
            if (group != null) group.alpha = 0f;
        }

        private void EnsureReady()
        {
            if (baseScaleCaptured) return;

            baseScaleCaptured = true;
            baseScale = Target.localScale;
            group = GetComponent<CanvasGroup>();
        }

        private void CancelTweens()
        {
            scaleTween.Cancel();
            fadeTween.Cancel();
        }
    }
}
