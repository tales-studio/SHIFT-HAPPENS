using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class InputContextService : MonoBehaviour, IInputContexts
{
    [Serializable]
    private class ContextProfile
    {
        public InputContext context;
        public InputContextProfile profile;
    }

    [SerializeField] private InputActionAsset actions;
    [SerializeField] private ContextProfile[] profiles = new ContextProfile[0];

    private GameManager gameManager;
    private ICutscenePlayer cutscenePlayer;
    private BaseInputModule blockedModule;
    private bool cutscenePlaying;
    private bool registered;

    public InputContext Current { get; private set; } = InputContext.Idle;

    public event Action<InputContext> Changed;

    private void Awake()
    {
        if (InputServices.HasContexts)
        {
            enabled = false;
            Destroy(this);
            return;
        }

        registered = true;
        InputServices.RegisterContexts(this);
    }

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
        }

        BindGameManager(GameManager.Instance);
    }

    private void OnDestroy()
    {
        if (!registered) return;

        if (cutscenePlayer != null)
        {
            cutscenePlayer.Started -= HandleCutsceneStarted;
            cutscenePlayer.Finished -= HandleCutsceneFinished;
        }

        BindGameManager(null);
        UnblockMenus();
        InputServices.Unregister(this);
    }

    private void Refresh()
    {
        InputContext context = Resolve();
        InputContextProfile profile = ProfileFor(context);
        ApplyActions(profile);
        ApplyMenus(profile);

        if (context == Current) return;

        Current = context;
        Changed?.Invoke(context);
    }

    private InputContext Resolve()
    {
        if (cutscenePlaying) return InputContext.Cutscene;
        if (gameManager == null) return InputContext.Idle;
        if (gameManager.CurrentPhase == GamePhase.Ended) return InputContext.Ended;
        if (gameManager.IsPaused) return InputContext.Paused;
        if (gameManager.isPlaying) return InputContext.Gameplay;

        return InputContext.Idle;
    }

    private InputContextProfile ProfileFor(InputContext context)
    {
        foreach (ContextProfile entry in profiles)
            if (entry.context == context) return entry.profile;

        return null;
    }

    private void ApplyActions(InputContextProfile profile)
    {
        if (actions == null) return;

        InputSystemUIInputModule uiModule = FindUIModule();

        foreach (InputActionMap map in actions.actionMaps)
        {
            foreach (InputAction action in map.actions)
            {
                if (IsUIAction(uiModule, action)) continue;

                if (profile != null && profile.Allows(action)) action.Enable();
                else action.Disable();
            }
        }
    }

    private static InputSystemUIInputModule FindUIModule()
    {
        EventSystem eventSystem = EventSystem.current;
        return eventSystem != null ? eventSystem.GetComponent<InputSystemUIInputModule>() : null;
    }

    private static bool IsUIAction(InputSystemUIInputModule module, InputAction action)
    {
        if (module == null) return false;

        return Matches(module.point, action)
            || Matches(module.move, action)
            || Matches(module.submit, action)
            || Matches(module.cancel, action)
            || Matches(module.leftClick, action)
            || Matches(module.middleClick, action)
            || Matches(module.rightClick, action)
            || Matches(module.scrollWheel, action)
            || Matches(module.trackedDevicePosition, action)
            || Matches(module.trackedDeviceOrientation, action);
    }

    private static bool Matches(InputActionReference reference, InputAction action)
    {
        return reference != null && reference.action != null && reference.action.id == action.id;
    }

    private void ApplyMenus(InputContextProfile profile)
    {
        if (profile != null && profile.BlocksUI) BlockMenus();
        else UnblockMenus();
    }

    private void BlockMenus()
    {
        if (blockedModule != null) return;

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        eventSystem.SetSelectedGameObject(null);

        BaseInputModule module = eventSystem.GetComponent<BaseInputModule>();
        if (module == null || !module.enabled) return;

        module.enabled = false;
        blockedModule = module;
    }

    private void UnblockMenus()
    {
        if (blockedModule != null) blockedModule.enabled = true;
        blockedModule = null;
    }

    private void BindGameManager(GameManager manager)
    {
        if (gameManager != null)
        {
            gameManager.OnPaused -= Refresh;
            gameManager.OnResumed -= Refresh;
            gameManager.OnPhaseChanged -= HandlePhaseChanged;
        }

        gameManager = manager;

        if (gameManager != null)
        {
            gameManager.OnPaused += Refresh;
            gameManager.OnResumed += Refresh;
            gameManager.OnPhaseChanged += HandlePhaseChanged;
        }

        Refresh();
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

    private void HandleCutsceneFinished(Cutscene cutscene)
    {
        cutscenePlaying = false;
        Refresh();
    }
}
