using UnityEngine;

namespace ShiftHappens.UI
{
    public class OpenScreenButton : UIButtonAction
    {
        [SerializeField] private UIScreen target;

        private MenuNavigator navigator;

        protected override void Awake()
        {
            base.Awake();
            navigator = GetComponentInParent<MenuNavigator>();
        }

        protected override void Execute()
        {
            if (navigator != null) navigator.Push(target);
        }
    }
}
