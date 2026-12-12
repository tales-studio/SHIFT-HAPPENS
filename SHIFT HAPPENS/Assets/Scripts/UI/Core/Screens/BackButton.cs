namespace ShiftHappens.UI
{
    public class BackButton : UIButtonAction
    {
        private MenuNavigator navigator;

        protected override void Awake()
        {
            base.Awake();
            navigator = GetComponentInParent<MenuNavigator>();
        }

        protected override void Execute()
        {
            if (navigator != null) navigator.Pop();
        }
    }
}
