using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(Button))]
    public abstract class CycleControl : MonoBehaviour, IMoveHandler
    {
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;

        private Button button;
        private bool interactable = true;

        protected Button MainButton => button != null ? button : (button = GetComponent<Button>());

        protected virtual int OptionIndex => -1;
        protected virtual int OptionCount => 0;

        private bool KnowsPosition => OptionCount > 0 && OptionIndex >= 0;
        private bool CanGoPrevious => !KnowsPosition || OptionIndex > 0;
        private bool CanGoNext => !KnowsPosition || OptionIndex < OptionCount - 1;

        protected virtual void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(CycleNext);
            if (previousButton != null) previousButton.onClick.AddListener(Previous);
            if (nextButton != null) nextButton.onClick.AddListener(Next);
        }

        protected virtual void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(CycleNext);
            if (previousButton != null) previousButton.onClick.RemoveListener(Previous);
            if (nextButton != null) nextButton.onClick.RemoveListener(Next);
        }

        protected virtual void OnEnable()
        {
            Refresh();
        }

        protected virtual void OnDisable() { }

        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) Previous();
            else if (eventData.moveDir == MoveDirection.Right) Next();
        }

        public void Refresh()
        {
            if (valueLabel != null) valueLabel.text = CurrentText();
            RefreshArrows();
        }

        protected void SetInteractable(bool interactable)
        {
            this.interactable = interactable;
            MainButton.interactable = interactable;
            RefreshArrows();
        }

        protected abstract void Step(int direction);

        protected abstract string CurrentText();

        private void RefreshArrows()
        {
            if (previousButton != null) previousButton.interactable = interactable && CanGoPrevious;
            if (nextButton != null) nextButton.interactable = interactable && CanGoNext;
        }

        private void CycleNext() => Step(1);

        private void Next()
        {
            if (CanGoNext) Step(1);
        }

        private void Previous()
        {
            if (CanGoPrevious) Step(-1);
        }
    }
}
