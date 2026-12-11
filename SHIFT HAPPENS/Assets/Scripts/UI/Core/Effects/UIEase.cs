using UnityEngine;

namespace ShiftHappens.UI
{
    public enum UIEase : byte
    {
        Linear,
        SmoothStep,
        InQuad,
        OutQuad,
        InOutQuad,
        OutCubic,
        InOutCubic,
        OutBack
    }

    public enum UITimeMode : byte
    {
        Unscaled,
        Scaled
    }

    public static class UIEasing
    {
        private const float BackOvershoot = 1.70158f;

        public static float Evaluate(UIEase ease, float t)
        {
            t = Mathf.Clamp01(t);

            switch (ease)
            {
                case UIEase.Linear:
                    return t;
                case UIEase.InQuad:
                    return t * t;
                case UIEase.OutQuad:
                    return 1f - (1f - t) * (1f - t);
                case UIEase.InOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case UIEase.OutCubic:
                {
                    float inv = 1f - t;
                    return 1f - inv * inv * inv;
                }
                case UIEase.InOutCubic:
                    return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case UIEase.OutBack:
                {
                    float shifted = t - 1f;
                    return 1f + (BackOvershoot + 1f) * shifted * shifted * shifted + BackOvershoot * shifted * shifted;
                }
                default:
                    return Mathf.SmoothStep(0f, 1f, t);
            }
        }
    }
}
