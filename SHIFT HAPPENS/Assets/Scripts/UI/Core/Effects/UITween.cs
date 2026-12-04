using System;
using System.Collections;
using UnityEngine;

namespace ShiftHappens.UI
{
    public static class UITween
    {
        public static IEnumerator Run(float duration, Action<float> step, Func<bool> isCancelled = null)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (IsCancelled(isCancelled)) yield break;

                elapsed += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (!IsCancelled(isCancelled)) step(1f);
        }

        public static IEnumerator Fade(CanvasGroup group, float target, float duration, Func<bool> isCancelled = null)
        {
            float start = group.alpha;
            return Run(duration, progress => group.alpha = Mathf.Lerp(start, target, Smooth(progress)), isCancelled);
        }

        public static IEnumerator Move(RectTransform rect, Vector2 target, float duration)
        {
            Vector2 start = rect.anchoredPosition;
            return Run(duration, progress => rect.anchoredPosition = Vector2.Lerp(start, target, Smooth(progress)));
        }

        public static IEnumerator Scale(Transform transform, float target, float duration)
        {
            float start = transform.localScale.x;
            return Run(duration, progress => transform.localScale = Vector3.one * Mathf.Lerp(start, target, Smooth(progress)));
        }

        public static IEnumerator Shake(Transform transform, float duration, int shakes, float angle)
        {
            return Run(duration, progress => transform.localRotation = Quaternion.Euler(0f, 0f, ShakeAngle(progress, shakes, angle)));
        }

        public static float ShakeAngle(float progress, int shakes, float angle)
        {
            return Mathf.Sin(progress * shakes * Mathf.PI * 2f) * angle * (1f - progress);
        }

        public static float Smooth(float progress) => Mathf.SmoothStep(0f, 1f, progress);

        private static bool IsCancelled(Func<bool> isCancelled) => isCancelled != null && isCancelled();
    }
}
