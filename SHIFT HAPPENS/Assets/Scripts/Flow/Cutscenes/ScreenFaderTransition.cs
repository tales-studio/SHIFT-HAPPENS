using System.Collections;

public sealed class ScreenFaderTransition : ICutsceneTransition
{
    public IEnumerator FadeOut() => SceneServices.Fader.FadeOut();
    public IEnumerator FadeIn() => SceneServices.Fader.FadeIn();
}
