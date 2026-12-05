using UnityEngine;

namespace ShiftHappens.Cutscenes
{
    public static class CutsceneServices
    {
        private static CutscenePlayerRouter players = new CutscenePlayerRouter();
        private static ICutsceneProgress progress;
        private static ICutsceneTransition transition;

        public static ICutscenePlayer Player => players;
        public static ICutsceneProgress Progress => progress ??= new PlayerPrefsCutsceneProgress();
        public static ICutsceneTransition Transition => transition ?? NullCutsceneTransition.Instance;

        public static void Register(ICutscenePlayer cutscenePlayer)
        {
            players.Add(cutscenePlayer);
        }

        public static void Register(ICutsceneProgress cutsceneProgress)
        {
            progress = cutsceneProgress;
        }

        public static void Register(ICutsceneTransition cutsceneTransition)
        {
            transition = cutsceneTransition;
        }

        public static void Unregister(object owner)
        {
            if (owner is ICutscenePlayer cutscenePlayer) players.Remove(cutscenePlayer);
            if (ReferenceEquals(progress, owner)) progress = null;
            if (ReferenceEquals(transition, owner)) transition = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            players = new CutscenePlayerRouter();
            progress = null;
            transition = null;
        }
    }
}
