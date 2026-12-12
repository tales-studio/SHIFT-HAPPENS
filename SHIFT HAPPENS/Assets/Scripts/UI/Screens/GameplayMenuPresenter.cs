using System;

public interface IGameplayMenuView
{
    void ShowPause();
    void CloseMenus();
    void ShowShiftEnded(bool survived);
    bool TryHandleBack();
}

public sealed class GameplayMenuPresenter : IDisposable
{
    private readonly IGameplayMenuView view;
    private IPauseService pause;
    private IShiftFlowEvents shiftFlow;

    public GameplayMenuPresenter(IGameplayMenuView view)
    {
        this.view = view ?? throw new ArgumentNullException(nameof(view));
    }

    public void SetServices(IPauseService pauseService, IShiftFlowEvents shiftFlowEvents)
    {
        BindPause(pauseService);
        BindShiftFlow(shiftFlowEvents);
    }

    public void HandlePauseInput()
    {
        if (TaskMinigameHost.Instance != null &&
            TaskMinigameHost.Instance.TryCancelOpenMinigame())
            return;

        if (shiftFlow != null && shiftFlow.IsShiftEnded)
        {
            view.TryHandleBack();
            return;
        }

        if (pause == null) return;

        if (!pause.IsPaused) pause.Pause();
        else GoBack();
    }

    public void HandleBackInput()
    {
        if (shiftFlow != null && shiftFlow.IsShiftEnded)
        {
            view.TryHandleBack();
            return;
        }

        if (pause != null && pause.IsPaused) GoBack();
    }

    public void Dispose()
    {
        UnbindPause();
        UnbindShiftFlow();
    }

    private void GoBack()
    {
        if (!view.TryHandleBack() && pause != null) pause.Resume();
    }

    private void BindPause(IPauseService service)
    {
        if (ReferenceEquals(pause, service)) return;

        UnbindPause();
        pause = service;
        if (pause == null) return;

        pause.OnPaused += HandlePaused;
        pause.OnResumed += HandleResumed;
    }

    private void UnbindPause()
    {
        if (pause == null) return;

        pause.OnPaused -= HandlePaused;
        pause.OnResumed -= HandleResumed;
        pause = null;
    }

    private void BindShiftFlow(IShiftFlowEvents source)
    {
        if (ReferenceEquals(shiftFlow, source)) return;

        UnbindShiftFlow();
        shiftFlow = source;
        if (shiftFlow == null) return;

        shiftFlow.OnShiftEnded += HandleShiftEnded;
    }

    private void UnbindShiftFlow()
    {
        if (shiftFlow == null) return;

        shiftFlow.OnShiftEnded -= HandleShiftEnded;
        shiftFlow = null;
    }

    private void HandlePaused() => view.ShowPause();

    private void HandleResumed() => view.CloseMenus();

    private void HandleShiftEnded(ShiftResult result) => view.ShowShiftEnded(result == ShiftResult.Survived);
}
