using ShiftHappens.Cutscenes;
using ShiftHappens.UI;

public class ReloadSceneButton : UIButtonAction
{
    protected override void Execute()
    {
        if (SceneServices.Loader.IsLoading) return;

        if (CutsceneServices.Player.IsPlaying && UIServices.Pause == null)
        {
            CutsceneServices.Player.Restart();
            return;
        }

        SceneServices.Loader.Reload();
    }
}
