using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class StartGameButton : MonoBehaviour
{
    [SerializeField] private Cutscene intro;
    [SerializeField] private SceneId scene = SceneId.Gameplay;

    private bool starting;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(StartGame);
    }

    private void StartGame()
    {
        if (starting || SceneServices.Loader.IsLoading) return;

        starting = true;
        StartCoroutine(StartRoutine());
    }

    private IEnumerator StartRoutine()
    {
        if (intro != null && !CutsceneServices.Progress.HasSeen(intro))
        {
            yield return SceneServices.Fader.FadeOut();
            AudioServices.Music.StopMusic();

            CutsceneHandle playback = CutsceneServices.Player.Play(intro);
            yield return playback;

            if (playback.Result != CutsceneResult.Failed) CutsceneServices.Progress.MarkSeen(intro);
        }

        SceneServices.Loader.Load(scene);
    }
}
