using ShiftHappens.Cutscenes;
using ShiftHappens.Sequences;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ReplayTutorialButton : MonoBehaviour
{
    [SerializeField] private SceneId scene = SceneId.Gameplay;
    [SerializeField] private TutorialProgress progress;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(Replay);
    }

    private bool HasPlayedOnce => progress != null && progress.HasSeen;

    private void OnEnable()
    {
        button.interactable = !CutsceneServices.Player.IsPlaying && HasPlayedOnce && DirectorAllowsReplay();
    }

    private bool DirectorAllowsReplay()
    {
        TutorialDirector director = FindFirstObjectByType<TutorialDirector>();
        return director == null || director.CanReplay;
    }

    private void Replay()
    {
        TutorialDirector director = FindFirstObjectByType<TutorialDirector>();

        if (director != null)
        {
            director.Replay();
            return;
        }

        if (progress != null) progress.Reset();
        SceneServices.Loader.Load(scene);
    }
}
