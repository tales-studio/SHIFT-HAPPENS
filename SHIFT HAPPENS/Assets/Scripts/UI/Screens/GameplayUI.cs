using UnityEngine;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class GameplayUI : MonoBehaviour
{
    [SerializeField] private MenuNavigator navigator;

    [Header("Screens")]
    [SerializeField] private UIScreen pauseScreen;
    [SerializeField] private UIScreen survivedScreen;
    [SerializeField] private UIScreen failedScreen;
    [SerializeField] private GameObject survivedBackdrop;

    private IPauseService pause;
    private IShiftFlowEvents shiftFlow;
    private IHudInput hud;

    private void OnEnable()
    {
        UIServices.Changed += BindServices;
        BindServices();
    }

    private void OnDisable()
    {
        UIServices.Changed -= BindServices;
        UnbindHud();
    }

    private void OnDestroy()
    {
        UnbindPause();
        UnbindShiftFlow();
    }

    private void BindServices()
    {
        BindHud(UIServices.Hud);
        BindPause(UIServices.Pause);
        BindShiftFlow(UIServices.ShiftFlow);
    }

    private void BindHud(IHudInput source)
    {
        if (ReferenceEquals(hud, source)) return;

        UnbindHud();
        hud = source;
        if (hud == null) return;

        hud.PausePressed += HandlePauseInput;
        hud.BackPressed += HandleBackInput;
    }

    private void UnbindHud()
    {
        if (hud == null) return;

        hud.PausePressed -= HandlePauseInput;
        hud.BackPressed -= HandleBackInput;
        hud = null;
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

    private void HandlePauseInput()
    {
        if (shiftFlow != null && shiftFlow.IsShiftEnded)
        {
            navigator.TryHandleBack();
            return;
        }

        if (pause == null) return;

        if (!pause.IsPaused) pause.Pause();
        else GoBack();
    }

    private void HandleBackInput()
    {
        if (shiftFlow != null && shiftFlow.IsShiftEnded)
        {
            navigator.TryHandleBack();
            return;
        }

        if (pause != null && pause.IsPaused) GoBack();
    }

    private void GoBack()
    {
        if (!navigator.TryHandleBack() && pause != null) pause.Resume();
    }

    private void HandlePaused()
    {
        navigator.CloseAll();
        navigator.Push(pauseScreen);
    }

    private void HandleResumed()
    {
        navigator.CloseAll();
    }

    private void HandleShiftEnded(ShiftResult result)
    {
        navigator.CloseAll();

        bool survived = result == ShiftResult.Survived;
        if (survivedBackdrop != null) survivedBackdrop.SetActive(survived);
        navigator.Push(survived ? survivedScreen : failedScreen);
    }
}
