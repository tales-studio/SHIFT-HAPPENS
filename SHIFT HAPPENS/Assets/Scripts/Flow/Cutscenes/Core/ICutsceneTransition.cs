using System.Collections;

namespace ShiftHappens.Cutscenes
{
    public interface ICutsceneTransition
    {
        IEnumerator FadeOut();
        IEnumerator FadeIn();
    }
}
