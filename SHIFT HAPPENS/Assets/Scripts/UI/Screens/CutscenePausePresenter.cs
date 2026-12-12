using System;
using ShiftHappens.Cutscenes;

public interface ICutscenePauseView
{
    void ShowPause();
    void CloseMenus();
    bool TryHandleBack();
}

public sealed class CutscenePausePresenter : IDisposable
{
    private readonly ICutscenePauseView view;
    private readonly Func<bool> isBlocked;
    private ICutscenePlayer player;

    public CutscenePausePresenter(ICutscenePauseView view, Func<bool> isBlocked = null)
    {
        this.view = view ?? throw new ArgumentNullException(nameof(view));
        this.isBlocked = isBlocked;
    }

    public void SetPlayer(ICutscenePlayer cutscenePlayer)
    {
        if (ReferenceEquals(player, cutscenePlayer)) return;

        UnbindPlayer();
        player = cutscenePlayer;
        if (player == null) return;

        player.Paused += HandlePaused;
        player.Resumed += HandleResumed;
        player.Finished += HandleFinished;
    }

    public void HandlePauseInput()
    {
        if (IsBlocked() || player == null || !player.IsPlaying) return;

        if (!player.IsPaused) player.Pause();
        else GoBack();
    }

    public void HandleBackInput()
    {
        if (IsBlocked() || player == null || !player.IsPlaying || !player.IsPaused) return;

        GoBack();
    }

    public void Dispose()
    {
        UnbindPlayer();
    }

    private bool IsBlocked() => isBlocked != null && isBlocked();

    private void GoBack()
    {
        if (!view.TryHandleBack() && player != null) player.Resume();
    }

    private void UnbindPlayer()
    {
        if (player == null) return;

        player.Paused -= HandlePaused;
        player.Resumed -= HandleResumed;
        player.Finished -= HandleFinished;
        player = null;
    }

    private void HandlePaused() => view.ShowPause();

    private void HandleResumed() => view.CloseMenus();

    private void HandleFinished(Cutscene cutscene, CutsceneResult result) => view.CloseMenus();
}
