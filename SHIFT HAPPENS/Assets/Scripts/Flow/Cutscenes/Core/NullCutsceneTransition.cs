using System.Collections;

namespace ShiftHappens.Cutscenes
{
    public sealed class NullCutsceneTransition : ICutsceneTransition
    {
        public static readonly NullCutsceneTransition Instance = new NullCutsceneTransition();

        private NullCutsceneTransition() { }

        public IEnumerator FadeOut() { yield break; }
        public IEnumerator FadeIn() { yield break; }
    }
}
