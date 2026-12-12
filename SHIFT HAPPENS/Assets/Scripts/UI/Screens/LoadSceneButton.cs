using UnityEngine;
using ShiftHappens.UI;

public class LoadSceneButton : UIButtonAction
{
    [SerializeField] private SceneId scene = SceneId.Gameplay;

    protected override void Execute()
    {
        if (SceneServices.Loader.IsLoading) return;

        SceneServices.Loader.Load(scene);
    }
}
