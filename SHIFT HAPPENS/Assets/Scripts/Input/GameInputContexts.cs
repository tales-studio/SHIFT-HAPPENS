using UnityEngine;
using UnityEngine.SceneManagement;
using ShiftHappens.Input;
using ShiftHappens.Cutscenes;

[DisallowMultipleComponent]
public class GameInputContexts : MonoBehaviour
{
    [SerializeField] private InputContextProfile gameplayProfile;
    [SerializeField] private InputContextProfile pausedProfile;
    [SerializeField] private InputContextProfile endedProfile;
    [SerializeField] private InputContextProfile cutsceneProfile;

    private GameManager gameManager;
    private ICutscenePlayer cutscenePlayer;
    private bool cutscenePlaying;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        cutscenePlayer = CutsceneServices.Player;
        if (cutscenePlayer != null)
        {
            cutscenePlayer.Started += HandleCutsceneStarted;
            cutscenePlayer.Finished += HandleCutsceneFinished;
            cutscenePlayer.Paused += Refresh;
            cutscenePlayer.Resumed += Refresh;
        }

        BindGameManager(GameManager.Instance);
    }

    private void OnDestroy()
    {
        if (cutscenePlayer != null)
        {
            cutscenePlayer.Started -= HandleCutsceneStarted;
            cutscenePlayer.Finished -= HandleCutsceneFinished;
            cutscenePlayer.Paused -= Refresh;
            cutscenePlayer.Resumed -= Refresh;
        }

        UnbindGameManager();
        InputServices.Contexts.Release(this);
    }

    private void Refresh()
    {
        InputServices.Contexts.Push(Resolve(), this);
    }

    private InputContextProfile Resolve()
    {
        if (cutscenePlaying)
            return cutscenePlayer != null && cutscenePlayer.IsPaused ? pausedProfile : cutsceneProfile;
        if (gameManager == null) return null;
        if (gameManager.CurrentPhase == GamePhase.Ended) return endedProfile;
        if (gameManager.IsPaused) return pausedProfile;
        if (gameManager.isPlaying) return gameplayProfile;

        return null;
    }

    private void BindGameManager(GameManager manager)
    {
        UnbindGameManager();
        gameManager = manager;

        if (gameManager != null)
        {
            gameManager.OnPaused += Refresh;
            gameManager.OnResumed += Refresh;
            gameManager.OnPhaseChanged += HandlePhaseChanged;
        }

        Refresh();
    }

    private void UnbindGameManager()
    {
        if (gameManager == null) return;

        gameManager.OnPaused -= Refresh;
        gameManager.OnResumed -= Refresh;
        gameManager.OnPhaseChanged -= HandlePhaseChanged;
        gameManager = null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindGameManager(GameManager.Instance);
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        Refresh();
    }

    private void HandleCutsceneStarted(Cutscene cutscene)
    {
        cutscenePlaying = true;
        Refresh();
    }

    private void HandleCutsceneFinished(Cutscene cutscene, CutsceneResult result)
    {
        cutscenePlaying = false;
        Refresh();
    }
}
