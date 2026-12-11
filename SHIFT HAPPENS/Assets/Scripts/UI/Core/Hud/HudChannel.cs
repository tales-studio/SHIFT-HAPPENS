using System;
using UnityEngine;

namespace ShiftHappens.UI
{
    [CreateAssetMenu(menuName = "UI/HUD Channel")]
    public class HudChannel : ScriptableObject
    {
        public event Action<bool, bool> VisibilityRequested;

        public void Show(bool instant = false) => SetVisible(true, instant);

        public void Hide(bool instant = false) => SetVisible(false, instant);

        public void SetVisible(bool visible, bool instant = false)
        {
            VisibilityRequested?.Invoke(visible, instant);
        }
    }
}
