using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(Button))]
    public abstract class CycleControl : MonoBehaviour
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
            bool canPrevious = interactable && CanGoPrevious;
            bool canNext = interactable && CanGoNext;

            if (previousButton != null) previousButton.interactable = canPrevious;
            if (nextButton != null) nextButton.interactable = canNext;

            LinkArrows(canPrevious, canNext);
            KeepSelectionOnUsableArrow();
        }

        private void LinkArrows(bool canPrevious, bool canNext)
        {
            Navigation main = MainButton.navigation;
            if (main.mode != Navigation.Mode.Explicit) return;

            main.selectOnLeft = canPrevious ? previousButton : null;
            main.selectOnRight = canNext ? nextButton : null;
            MainButton.navigation = main;

            if (previousButton != null) previousButton.navigation = ArrowNavigation(main, null, MainButton);
            if (nextButton != null) nextButton.navigation = ArrowNavigation(main, MainButton, null);
        }

        private static Navigation ArrowNavigation(Navigation main, Selectable left, Selectable right)
        {
            return new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = main.selectOnUp,
                selectOnDown = main.selectOnDown,
                selectOnLeft = left,
                selectOnRight = right
            };
        }

        private void KeepSelectionOnUsableArrow()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || !MainButton.IsInteractable()) return;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected == null) return;

            bool onDeadPrevious = previousButton != null && selected == previousButton.gameObject && !previousButton.interactable;
            bool onDeadNext = nextButton != null && selected == nextButton.gameObject && !nextButton.interactable;
            if (onDeadPrevious || onDeadNext) eventSystem.SetSelectedGameObject(MainButton.gameObject);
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
