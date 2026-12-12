using UnityEngine;

namespace ShiftHappens.UI
{
    public static class UISoundServices
    {
        private sealed class NullFeedback : IUISoundFeedback
        {
            public static readonly NullFeedback Instance = new NullFeedback();
            public void Play(UISoundCue cue) { }
        }

        private static IUISoundFeedback current;

        public static IUISoundFeedback Current => current ?? NullFeedback.Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
        }

        public static void Register(IUISoundFeedback feedback)
        {
            current = feedback;
        }

        public static void Unregister(IUISoundFeedback owner)
        {
            if (ReferenceEquals(current, owner)) current = null;
        }

        public static void Play(UISoundCue cue) => Current.Play(cue);
    }
}
