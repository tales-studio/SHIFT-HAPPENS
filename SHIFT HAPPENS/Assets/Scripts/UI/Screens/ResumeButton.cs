using ShiftHappens.Cutscenes;
using ShiftHappens.UI;

public class ResumeButton : UIButtonAction
{
    protected override void Execute()
    {
        if (SceneServices.Loader.IsLoading) return;

        if (CutsceneServices.Player.IsPaused) CutsceneServices.Player.Resume();
        else if (UIServices.Pause != null) UIServices.Pause.Resume();
    }
}
