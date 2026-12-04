using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(Graphic))]
    public class FadeInOnEnable : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float duration = 0.25f;

        private Graphic graphic;
        private float targetAlpha;

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
            targetAlpha = graphic.color.a;
        }

        private void OnEnable()
        {
            SetAlpha(0f);
            StartCoroutine(UITween.Run(duration, progress => SetAlpha(targetAlpha * progress)));
        }

        private void OnDisable()
        {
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
