using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(Graphic))]
    public class FadeInOnEnable : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float duration = 0.25f;
        [SerializeField] private UIEase ease = UIEase.Linear;

        private Graphic graphic;
        private float targetAlpha;
        private TweenHandle fadeTween;

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
            targetAlpha = graphic.color.a;
        }

        private void OnEnable()
        {
            fadeTween.Cancel();
            SetAlpha(0f);
            fadeTween = UITween.Fade(graphic, targetAlpha, duration, ease);
        }

        private void OnDisable()
        {
            fadeTween.Cancel();
            SetAlpha(targetAlpha);
        }

        private void SetAlpha(float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
