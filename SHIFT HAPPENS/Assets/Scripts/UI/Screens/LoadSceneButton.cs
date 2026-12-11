using UnityEngine;
using ShiftHappens.UI;

public class LoadSceneButton : UIButtonAction
{
    [SerializeField] private SceneId scene = SceneId.Gameplay;

    protected override void Execute()
    {
        SceneServices.Loader.Load(scene);
    }
}
