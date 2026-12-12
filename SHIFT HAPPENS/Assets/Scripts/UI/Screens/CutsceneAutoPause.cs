using ShiftHappens.Cutscenes;
using ShiftHappens.UI;

public class CutsceneAutoPause : FocusAutoPause
{
    protected override void OnPauseRequested()
    {
        if (SceneServices.Loader.IsLoading) return;
        if (CutsceneServices.Player.IsPlaying) CutsceneServices.Player.Pause();
    }
}
