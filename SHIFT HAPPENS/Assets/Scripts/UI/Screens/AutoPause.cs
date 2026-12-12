using ShiftHappens.Cutscenes;
using ShiftHappens.UI;

public class AutoPause : FocusAutoPause
{
    protected override void OnPauseRequested()
    {
        if (CutsceneServices.Player.IsPlaying) return;
        if (UIServices.Pause != null) UIServices.Pause.Pause();
    }
}
