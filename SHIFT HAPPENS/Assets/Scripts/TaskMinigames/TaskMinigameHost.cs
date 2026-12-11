using UnityEngine;

/// <summary>
/// Owns the shared task overlay and the single minigame screen currently open.
/// Place it on the GameObject that owns the CanvasGroup for the task overlay.
/// </summary>
[DisallowMultipleComponent]
public sealed class TaskMinigameHost : MonoBehaviour
{
    public static TaskMinigameHost Instance { get; private set; }

    [SerializeField] private CanvasGroup overlay;
    [SerializeField] private Transform contentRoot;

    private TaskLogic currentTask;
    private TaskMinigameBase currentScreen;
    private PlayerInputReader activeInputReader;
    private float timeScaleBeforeMinigame = 1f;
    private bool ownsPause;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Debug.LogError("More than one TaskMinigameHost is active in this scene.", this);
            return;
        }

        Instance = this;

        if (overlay == null)
            overlay = GetComponent<CanvasGroup>();

        SetOverlayVisible(false);
    }

    private void OnDestroy()
    {
        EndMinigameSession();

        if (Instance == this)
            Instance = null;
    }

    public void Open(TaskLogic task, TaskMinigameBase screenPrefab)
    {
        if (task == null || !task.isActive || screenPrefab == null || contentRoot == null)
            return;

        if (currentScreen != null)
            CancelCurrentTask(currentScreen);

        currentTask = task;
        currentScreen = Instantiate(screenPrefab, contentRoot, false);
        BeginMinigameSession();
        SetOverlayVisible(true);
        currentScreen.Begin(task, this);
    }

    public bool TryCancelOpenMinigame()
    {
        if (currentScreen == null)
            return false;

        CancelCurrentTask(currentScreen);
        return true;
    }

    internal void CompleteCurrentTask(TaskMinigameBase screen)
    {
        if (screen == null || screen != currentScreen)
            return;

        TaskLogic task = currentTask;
        CloseScreen();

        if (task != null && task.isActive)
            task.Complete();
    }

    internal void CancelCurrentTask(TaskMinigameBase screen)
    {
        if (screen == null || screen != currentScreen)
            return;

        CloseScreen();
    }

    private void CloseScreen()
    {
        TaskMinigameBase screen = currentScreen;
        currentScreen = null;
        currentTask = null;
        EndMinigameSession();
        SetOverlayVisible(false);

        if (screen != null)
            Destroy(screen.gameObject);
    }

    private void BeginMinigameSession()
    {
        timeScaleBeforeMinigame = Time.timeScale;
        Time.timeScale = 0f;
        ownsPause = true;

        SetPlayerLock(LockTarget.Movement, true);
        SetPlayerLock(LockTarget.Interaction, true);

        activeInputReader = FindFirstObjectByType<PlayerInputReader>();
        if (activeInputReader != null)
            activeInputReader.Interacted += HandleCancelInput;
    }

    private void EndMinigameSession()
    {
        if (activeInputReader != null)
        {
            activeInputReader.Interacted -= HandleCancelInput;
            activeInputReader = null;
        }

        SetPlayerLock(LockTarget.Movement, false);
        SetPlayerLock(LockTarget.Interaction, false);

        if (ownsPause)
        {
            Time.timeScale = timeScaleBeforeMinigame;
            ownsPause = false;
        }
    }

    private void SetPlayerLock(LockTarget target, bool locked)
    {
        if (!Lockables.TryGet(target, out ILockable lockable))
            return;

        if (locked) lockable.AddLock(this);
        else lockable.RemoveLock(this);
    }

    private void HandleCancelInput()
    {
        if (currentScreen != null)
            CancelCurrentTask(currentScreen);
    }

    private void SetOverlayVisible(bool visible)
    {
        if (overlay == null)
            return;

        overlay.alpha = visible ? 1f : 0f;
        overlay.interactable = visible;
        overlay.blocksRaycasts = visible;
    }
}
