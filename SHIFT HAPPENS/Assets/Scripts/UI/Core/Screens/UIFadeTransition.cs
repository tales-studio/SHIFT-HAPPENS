using System;
using UnityEngine;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class UIFadeTransition : MonoBehaviour, IUITransition
    {
        [SerializeField, Min(0f)] private float showDuration = 0.2f;
        [SerializeField, Min(0f)] private float hideDuration = 0.15f;
        [SerializeField] private UIEase showEase = UIEase.OutQuad;
        [SerializeField] private UIEase hideEase = UIEase.InQuad;

        private CanvasGroup group;
        private TweenHandle activeTween;

        private CanvasGroup Group => group != null ? group : (group = GetComponent<CanvasGroup>());

        private void OnDisable()
        {
            activeTween.Cancel();
        }

        public TweenHandle PlayShow(Action onComplete = null)
        {
            activeTween.Cancel();
            Group.alpha = 0f;
            activeTween = UITween.Fade(Group, 1f, showDuration, showEase, onComplete: onComplete);
            return activeTween;
        }

        public TweenHandle PlayHide(Action onComplete = null)
        {
            activeTween.Cancel();
            activeTween = UITween.Fade(Group, 0f, hideDuration, hideEase, onComplete: onComplete);
            return activeTween;
        }

        public void SnapShown()
        {
            activeTween.Cancel();
            Group.alpha = 1f;
        }

        public void SnapHidden()
        {
            activeTween.Cancel();
            Group.alpha = 0f;
        }
    }
}
