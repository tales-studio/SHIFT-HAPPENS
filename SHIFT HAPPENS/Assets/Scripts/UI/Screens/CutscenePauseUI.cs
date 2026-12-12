using System.Collections.Generic;
using UnityEngine;
using ShiftHappens.Cutscenes;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class CutscenePauseUI : MonoBehaviour, ICutscenePauseView
{
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private UIScreen pauseScreen;

    private readonly List<MenuNavigator> suspendedNavigators = new List<MenuNavigator>();
    private CutscenePausePresenter presenter;
    private IHudInput hud;

    private void Awake()
    {
        presenter = new CutscenePausePresenter(this, () => SceneServices.Loader.IsLoading);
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
        ResumeOtherNavigators();
    }

    private void OnDestroy()
    {
        presenter?.Dispose();
        ResumeOtherNavigators();
    }

    public void ShowPause()
    {
        SuspendOtherNavigators();
        navigator.CloseAll();
        navigator.Push(pauseScreen);
    }

    public void CloseMenus()
    {
        navigator.CloseAll();
        ResumeOtherNavigators();
    }

    public bool TryHandleBack() => navigator.TryHandleBack();

    private void BindServices()
    {
        BindHud(UIServices.Hud);
        presenter.SetPlayer(CutsceneServices.Player);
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

    private void SuspendOtherNavigators()
    {
        ResumeOtherNavigators();

        foreach (MenuNavigator other in FindObjectsByType<MenuNavigator>(FindObjectsSortMode.None))
        {
            if (other == navigator) continue;

            other.Suspend(this);
            suspendedNavigators.Add(other);
        }
    }

    private void ResumeOtherNavigators()
    {
        for (int i = 0; i < suspendedNavigators.Count; i++)
        {
            if (suspendedNavigators[i] != null) suspendedNavigators[i].Resume(this);
        }

        suspendedNavigators.Clear();
    }
}
