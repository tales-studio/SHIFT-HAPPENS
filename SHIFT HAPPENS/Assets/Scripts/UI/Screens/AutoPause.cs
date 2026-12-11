using ShiftHappens.UI;

public class AutoPause : FocusAutoPause
{
    protected override void OnPauseRequested()
    {
        if (UIServices.Pause != null) UIServices.Pause.Pause();
    }
}
