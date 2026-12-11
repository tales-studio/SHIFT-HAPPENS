using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    public static class UITween
    {
        public static TweenHandle Fade(
            CanvasGroup group,
            float target,
            float duration,
            UIEase ease = UIEase.SmoothStep,
            UITimeMode timeMode = UITimeMode.Unscaled,
            Action onComplete = null)
        {
            if (group == null) return TweenHandle.None;

            return UITweenRunner.StartTween(
                UITweenKind.CanvasGroupAlpha,
                group,
                new Vector2(group.alpha, 0f),
                new Vector2(target, 0f),
                duration,
                ease,
                timeMode,
                onComplete);
        }

        public static TweenHandle Fade(
            Graphic graphic,
            float target,
            float duration,
            UIEase ease = UIEase.SmoothStep,
            UITimeMode timeMode = UITimeMode.Unscaled,
            Action onComplete = null)
        {
            if (graphic == null) return TweenHandle.None;

            return UITweenRunner.StartTween(
                UITweenKind.GraphicAlpha,
                graphic,
                new Vector2(graphic.color.a, 0f),
                new Vector2(target, 0f),
                duration,
                ease,
                timeMode,
                onComplete);
        }

        public static TweenHandle Move(
            RectTransform rect,
            Vector2 target,
            float duration,
            UIEase ease = UIEase.SmoothStep,
            UITimeMode timeMode = UITimeMode.Unscaled,
            Action onComplete = null)
        {
            if (rect == null) return TweenHandle.None;

            return UITweenRunner.StartTween(
                UITweenKind.AnchoredPosition,
                rect,
                rect.anchoredPosition,
                target,
                duration,
                ease,
                timeMode,
                onComplete);
        }

        public static TweenHandle Scale(
            Transform transform,
            float target,
            float duration,
            UIEase ease = UIEase.SmoothStep,
            UITimeMode timeMode = UITimeMode.Unscaled,
            Action onComplete = null)
        {
            if (transform == null) return TweenHandle.None;

            return UITweenRunner.StartTween(
                UITweenKind.UniformScale,
                transform,
                new Vector2(transform.localScale.x, 0f),
                new Vector2(target, 0f),
                duration,
                ease,
                timeMode,
                onComplete);
        }

        public static TweenHandle Shake(
            Transform transform,
            float duration,
            int shakes,
            float angle,
            UITimeMode timeMode = UITimeMode.Unscaled,
            Action onComplete = null)
        {
            if (transform == null) return TweenHandle.None;

            return UITweenRunner.StartTween(
                UITweenKind.ShakeZ,
                transform,
                new Vector2(shakes, 0f),
                new Vector2(angle, 0f),
                duration,
                UIEase.Linear,
                timeMode,
                onComplete);
        }

        public static IEnumerator Wait(TweenHandle handle)
        {
            while (handle.IsActive) yield return null;
        }

        public static float ShakeAngle(float progress, int shakes, float angle)
        {
            return Mathf.Sin(progress * shakes * Mathf.PI * 2f) * angle * (1f - progress);
        }

        public static float Smooth(float progress) => Mathf.SmoothStep(0f, 1f, progress);
    }
}
