using System.Collections;
using ShiftHappens.Cutscenes;

public sealed class ScreenFaderTransition : ICutsceneTransition
{
    public IEnumerator FadeOut() => SceneServices.Fader.FadeOut();
    public IEnumerator FadeIn() => SceneServices.Fader.FadeIn();
}
