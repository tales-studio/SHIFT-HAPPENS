using System;

namespace ShiftHappens.UI
{
    public interface IUITransition
    {
        TweenHandle PlayShow(Action onComplete = null);
        TweenHandle PlayHide(Action onComplete = null);
        void SnapShown();
        void SnapHidden();
    }
}
