using System.Collections;

public interface ICutsceneTransition
{
    IEnumerator FadeOut();
    IEnumerator FadeIn();
}
