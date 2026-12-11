using ShiftHappens.UI;

public class ReloadSceneButton : UIButtonAction
{
    protected override void Execute()
    {
        SceneServices.Loader.Reload();
    }
}
