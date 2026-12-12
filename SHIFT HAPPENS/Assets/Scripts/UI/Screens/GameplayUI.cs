using UnityEngine;
using ShiftHappens.Cutscenes;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class GameplayUI : MonoBehaviour, IGameplayMenuView
{
    [SerializeField] private MenuNavigator navigator;

    [Header("Screens")]
    [SerializeField] private UIScreen pauseScreen;
    [SerializeField] private UIScreen survivedScreen;
    [SerializeField] private UIScreen failedScreen;
    [SerializeField] private GameObject survivedBackdrop;

    private GameplayMenuPresenter presenter;
    private IHudInput hud;

    private void Awake()
    {
        presenter = new GameplayMenuPresenter(this);
    }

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
        presenter?.Dispose();
    }

    public void ShowPause()
    {
        navigator.CloseAll();
        navigator.Push(pauseScreen);
    }

    public void CloseMenus()
    {
        navigator.CloseAll();
    }

    public void ShowShiftEnded(bool survived)
    {
        navigator.CloseAll();

        if (survivedBackdrop != null) survivedBackdrop.SetActive(survived);
        navigator.Push(survived ? survivedScreen : failedScreen);
    }

    public bool TryHandleBack() => navigator.TryHandleBack();

    private void BindServices()
    {
        BindHud(UIServices.Hud);
        presenter.SetServices(UIServices.Pause, UIServices.ShiftFlow, CutsceneServices.Player);
    }

    private void BindHud(IHudInput source)
    {
        if (ReferenceEquals(hud, source)) return;

        UnbindHud();
        hud = source;
        if (hud == null) return;

        hud.PausePressed += presenter.HandlePauseInput;
        hud.BackPressed += presenter.HandleBackInput;
    }

    private void UnbindHud()
    {
        if (hud == null) return;

        hud.PausePressed -= presenter.HandlePauseInput;
        hud.BackPressed -= presenter.HandleBackInput;
        hud = null;
    }
}
