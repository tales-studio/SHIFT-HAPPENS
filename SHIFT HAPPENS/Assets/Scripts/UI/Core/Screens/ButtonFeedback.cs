using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(Selectable))]
    public class ButtonFeedback : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        [Header("Outline")]
        [SerializeField] private bool showOutline = true;
        [SerializeField] private Color outlineColor = new Color(0.85f, 0.85f, 1f, 1f);
        [SerializeField, Min(0f)] private float outlineSize = 2f;
        [SerializeField] private Graphic highlightGraphic;

        [Header("Pop")]
        [SerializeField, Min(1f)] private float popScale = 1.05f;
        [SerializeField, Min(1f)] private float selectedScale = 1.02f;
        [SerializeField, Min(0f)] private float popDuration = 0.06f;
        [SerializeField, Min(0f)] private float settleDuration = 0.08f;

        [Header("Target")]
        [SerializeField] private Transform scaleTarget;

        private Graphic highlight;
        private Vector3 baseScale = Vector3.one;
        private TweenHandle scaleTween;
        private Action onPopComplete;

        private Transform Target => scaleTarget != null ? scaleTarget : transform;

        private void Awake()
        {
            if (scaleTarget == null && GetComponent<Selectable>() is Slider slider && slider.handleRect != null)
                scaleTarget = slider.handleRect;

            baseScale = Target.localScale;
            onPopComplete = HandlePopComplete;

            if (highlightGraphic != null)
            {
                highlight = highlightGraphic;
                highlight.enabled = false;
                return;
            }

            if (!showOutline || outlineSize <= 0f) return;

            highlight = CreateBorder(Target);
        }

        private void OnDisable()
        {
            scaleTween.Cancel();
            Target.localScale = baseScale;
            SetOutline(false);
        }

        public void OnSelect(BaseEventData eventData)
        {
            SetOutline(true);
            if (!isActiveAndEnabled) return;

            scaleTween.Cancel();
            scaleTween = UITween.Scale(Target, baseScale.x * popScale, popDuration, onComplete: onPopComplete);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            SetOutline(false);
            if (!isActiveAndEnabled) return;

            scaleTween.Cancel();
            scaleTween = UITween.Scale(Target, baseScale.x, settleDuration);
        }

        private void HandlePopComplete()
        {
            if (!isActiveAndEnabled) return;

            scaleTween = UITween.Scale(Target, baseScale.x * selectedScale, settleDuration);
        }

        private void SetOutline(bool visible)
        {
            if (highlight != null) highlight.enabled = visible;
        }

        private UIBorderGraphic CreateBorder(Transform parent)
        {
            GameObject borderObject = new GameObject(
                "SelectionOutline",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(UIBorderGraphic),
                typeof(LayoutElement));
            borderObject.layer = parent.gameObject.layer;

            RectTransform rect = (RectTransform)borderObject.transform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            LayoutElement layoutElement = borderObject.GetComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            UIBorderGraphic border = borderObject.GetComponent<UIBorderGraphic>();
            border.color = outlineColor;
            border.Thickness = outlineSize;
            border.raycastTarget = false;
            border.enabled = false;
            return border;
        }
    }
}
