using ShiftHappens.UI;

public class ResumeButton : UIButtonAction
{
    protected override void Execute()
    {
        if (UIServices.Pause != null) UIServices.Pause.Resume();
    }
}
