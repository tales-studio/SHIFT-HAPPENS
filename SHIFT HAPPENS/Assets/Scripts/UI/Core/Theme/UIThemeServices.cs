using System;
using UnityEngine;

namespace ShiftHappens.UI
{
    public static class UIThemeServices
    {
        public static UITheme Current { get; private set; }

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Changed = null;
        }

        public static void SetTheme(UITheme theme)
        {
            if (ReferenceEquals(Current, theme)) return;

            Current = theme;
            Changed?.Invoke();
        }

        public static void ClearTheme(UITheme owner)
        {
            if (!ReferenceEquals(Current, owner)) return;

            Current = null;
            Changed?.Invoke();
        }

        internal static void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}
