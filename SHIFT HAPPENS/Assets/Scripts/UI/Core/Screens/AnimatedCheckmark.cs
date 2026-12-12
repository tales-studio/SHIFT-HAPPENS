using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(Toggle))]
    public class AnimatedCheckmark : MonoBehaviour
    {
        [SerializeField] private Image checkmark;
        [SerializeField, Min(0.01f)] private float drawDuration = 0.22f;
        [SerializeField, Min(0.01f)] private float eraseDuration = 0.12f;
        [SerializeField, Min(1f)] private float popScale = 1.18f;

        private Toggle toggle;
        private bool shownOn;
        private float progress;
        private float popProgress = 1f;
        private Vector3 baseScale = Vector3.one;

        private void Awake()
        {
            toggle = GetComponent<Toggle>();
            if (checkmark == null) checkmark = toggle.graphic as Image;

            toggle.graphic = null;
            toggle.toggleTransition = Toggle.ToggleTransition.None;

            if (checkmark == null) return;

            checkmark.type = Image.Type.Filled;
            checkmark.fillMethod = Image.FillMethod.Horizontal;
            checkmark.fillOrigin = (int)Image.OriginHorizontal.Left;
            checkmark.canvasRenderer.SetAlpha(1f);
            baseScale = checkmark.rectTransform.localScale;
        }

        private void OnEnable()
        {
            if (checkmark == null) return;

            shownOn = toggle.isOn;
            progress = shownOn ? 1f : 0f;
            popProgress = 1f;
            Apply();
        }

        private void Update()
        {
            if (checkmark == null) return;

            if (toggle.isOn != shownOn)
            {
                shownOn = toggle.isOn;
                if (shownOn)
                {
                    progress = 0f;
                    popProgress = 0f;
                }
            }

            float target = shownOn ? 1f : 0f;
            bool animating = !Mathf.Approximately(progress, target) || popProgress < 1f;
            if (!animating) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float duration = shownOn ? drawDuration : eraseDuration;
            progress = Mathf.MoveTowards(progress, target, dt / duration);
            if (popProgress < 1f) popProgress = Mathf.Min(1f, popProgress + dt / (drawDuration * 1.6f));
            Apply();
        }

        private void Apply()
        {
            float fill = shownOn ? 1f - (1f - progress) * (1f - progress) : progress;
            checkmark.fillAmount = fill;
            checkmark.enabled = fill > 0f;

            float pop = 1f + (popScale - 1f) * Mathf.Sin(popProgress * Mathf.PI);
            checkmark.rectTransform.localScale = baseScale * pop;
        }

        private void OnDisable()
        {
            if (checkmark != null) checkmark.rectTransform.localScale = baseScale;
        }
    }
}
