using System;
using System.Collections.Generic;
using UnityEngine;

public enum GamePhase
{
    Menu,
    Normal,
    Blackout,
    Outbreak,
    Ended,
    Tutorial
}
public class GameManager : MonoBehaviour, IPauseService, IShiftFlowEvents
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private ShiftClock clock;
    [SerializeField] private int blackoutHour = 1;
    [SerializeField] private bool startOnPlay = true;

    public GamePhase CurrentPhase { get; private set; } = GamePhase.Menu;
    public bool isPlaying => CurrentPhase == GamePhase.Tutorial || CurrentPhase == GamePhase.Normal || CurrentPhase == GamePhase.Blackout || CurrentPhase == GamePhase.Outbreak;
    public bool IsShiftRunning => !IsShiftHeld && (CurrentPhase == GamePhase.Normal || CurrentPhase == GamePhase.Blackout || CurrentPhase == GamePhase.Outbreak);
    public bool IsShiftHeld => shiftHolds.Count > 0;
    public bool IsReplayingTutorial { get; private set; }
    public bool IsInTutorial => CurrentPhase == GamePhase.Tutorial || IsReplayingTutorial;
    public bool IsPaused { get; private set; }
    public bool IsShiftEnded => CurrentPhase == GamePhase.Ended;
    public ShiftResult Result { get; private set; }
    public ShiftClock Clock => clock;

    public event Action<GamePhase> OnPhaseChanged;
    public event Action<bool> OnTutorialReplayChanged;
    public event Action OnBlackout;
    public event Action<ShiftResult> OnShiftEnded;
    public event Action OnPaused;
    public event Action OnResumed;

    private readonly HashSet<object> shiftHolds = new HashSet<object>();

    public void AddShiftHold(object source)
    {
        shiftHolds.Add(source);
    }

    public void RemoveShiftHold(object source)
    {
        shiftHolds.Remove(source);
    }

    public void BeginTutorialReplay(object source)
    {
        Resume();
        AddShiftHold(source);
        SetReplayingTutorial(true);
    }

    public void EndTutorialReplay(object source)
    {
        SetReplayingTutorial(false);
        RemoveShiftHold(source);
    }

    private void SetReplayingTutorial(bool replaying)
    {
        if (IsReplayingTutorial == replaying) return;

        IsReplayingTutorial = replaying;
        OnTutorialReplayChanged?.Invoke(replaying);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveClock();
        UIServices.Register((IPauseService)this);
        UIServices.Register((IShiftFlowEvents)this);
        UIServices.Register(clock);
    }

    private void ResolveClock()
    {
        if (clock != null && clock.gameObject.scene.IsValid()) return;

        clock = FindFirstObjectByType<ShiftClock>();
        if (clock == null)
            Debug.LogError("GameManager: no ShiftClock found in the scene.", this);
    }

    private void Start()
    {
        if (clock == null) return;

        clock.OnHourChanged += HandleHourChanged;
        clock.OnShiftEnded += HandleShiftEnded;

        if (!startOnPlay) return;

        IShiftIntro intro = FindIntro();
        if (intro != null) intro.Play(StartTutorial, StartShiftAfterTutorial);
        else StartShift();
    }

    private static IShiftIntro FindIntro()
    {
        foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (behaviour is IShiftIntro intro) return intro;
        }

        return null;
    }

    private void OnDestroy()
    {
        if (clock != null)
        {
            clock.OnHourChanged -= HandleHourChanged;
            clock.OnShiftEnded -= HandleShiftEnded;
        }
        UIServices.Unregister(this);
        UIServices.Unregister(clock);
        if (Instance == this) Instance = null;
    }

    public void StartTutorial()
    {
        if (!CanChangeTo(GamePhase.Tutorial)) return;

        Time.timeScale = 1f;
        if (TaskManager.Instance != null) TaskManager.Instance.ClearTasks();
        clock.ResetClock();
        SetPhase(GamePhase.Tutorial);
        clock.StartClock();
    }

    public void StartShift()
    {
        if (!CanChangeTo(GamePhase.Normal)) return;

        bool clockAlreadyStarted = CurrentPhase == GamePhase.Tutorial;

        Time.timeScale = 1f;
        if (TaskManager.Instance != null) TaskManager.Instance.ClearTasks();
        if (!clockAlreadyStarted) clock.ResetClock();
        SetPhase(GamePhase.Normal);
        if (!clockAlreadyStarted) clock.StartClock();
    }

    public void StartShiftAfterTutorial()
    {
        if (IsValidTransition(CurrentPhase, GamePhase.Normal)) StartShift();
    }

    private void HandleHourChanged(int hour)
    {
        if (CurrentPhase == GamePhase.Normal && hour == blackoutHour)
            TriggerBlackout();
    }

    private void HandleShiftEnded()
    {
        EndShift(ShiftResult.Survived);
    }

    private void TriggerBlackout()
    {
        if (!CanChangeTo(GamePhase.Blackout)) return;

        //clock.StopClock();
        SetPhase(GamePhase.Blackout);
        OnBlackout?.Invoke();
    }

    public void StartOutbreak()
    {
        if (!CanChangeTo(GamePhase.Outbreak)) return;

        SetPhase(GamePhase.Outbreak);
        //clock.ResumeClock();
    }

    public void EndShift(ShiftResult result)
    {
        if (!CanChangeTo(GamePhase.Ended)) return;

        Resume();
        clock.StopClock();
        Result = result;
        SetPhase(GamePhase.Ended);
        OnShiftEnded?.Invoke(result);
    }

    public void Pause()
    {
        if (IsPaused || !isPlaying) return;

        IsPaused = true;
        Time.timeScale = 0f;
        OnPaused?.Invoke();
    }

    public void Resume()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;
        OnResumed?.Invoke();
    }

    private void SetPhase(GamePhase newPhase)
    {
        CurrentPhase = newPhase;
        OnPhaseChanged?.Invoke(newPhase);
    }

    private bool CanChangeTo(GamePhase newPhase)
    {
        if (IsValidTransition(CurrentPhase, newPhase)) return true;

        Debug.LogWarning("GameManager: can't go from " + CurrentPhase + " to " + newPhase + ".", this);
        return false;
    }

    private static bool IsValidTransition(GamePhase from, GamePhase to)
    {
        switch (from)
        {
            case GamePhase.Menu:
                return to == GamePhase.Normal || to == GamePhase.Tutorial;
            case GamePhase.Tutorial:
                return to == GamePhase.Normal;
            case GamePhase.Normal:
                return to == GamePhase.Blackout || to == GamePhase.Ended;
            case GamePhase.Blackout:
                return to == GamePhase.Outbreak || to == GamePhase.Ended;
            case GamePhase.Outbreak:
                return to == GamePhase.Ended;
            default:
                return false;
        }
    }
}
