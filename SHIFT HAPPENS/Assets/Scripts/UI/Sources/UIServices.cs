using System;
using UnityEngine;

public static class UIServices
{
    private static IPauseService pause;
    private static IShiftFlowEvents shiftFlow;
    private static IClockSource clock;
    private static IAnxietySource anxiety;
    private static ITaskEvents tasks;
    private static IBatteryState battery;
    private static ILocationTrackerSource locationTracker;
    private static IHudInput hud;

    public static event Action Changed;

    public static IPauseService Pause => pause;
    public static IShiftFlowEvents ShiftFlow => shiftFlow;
    public static IClockSource Clock => clock;
    public static IAnxietySource Anxiety => anxiety;
    public static ITaskEvents Tasks => tasks;
    public static IBatteryState Battery => battery;
    public static ILocationTrackerSource LocationTracker => locationTracker;
    public static IHudInput Hud => hud ?? NullHudInput.Instance;

    public static void Register(IPauseService service) => Set(ref pause, service);
    public static void Register(IShiftFlowEvents source) => Set(ref shiftFlow, source);
    public static void Register(IClockSource source) => Set(ref clock, source);
    public static void Register(IAnxietySource source) => Set(ref anxiety, source);
    public static void Register(ITaskEvents source) => Set(ref tasks, source);
    public static void Register(IBatteryState source) => Set(ref battery, source);
    public static void Register(ILocationTrackerSource source) => Set(ref locationTracker, source);
    public static void Register(IHudInput source) => Set(ref hud, source);

    public static void Unregister(object owner)
    {
        if (owner == null) return;

        bool changed = false;
        changed |= ClearIfMatch(ref pause, owner);
        changed |= ClearIfMatch(ref shiftFlow, owner);
        changed |= ClearIfMatch(ref clock, owner);
        changed |= ClearIfMatch(ref anxiety, owner);
        changed |= ClearIfMatch(ref tasks, owner);
        changed |= ClearIfMatch(ref battery, owner);
        changed |= ClearIfMatch(ref locationTracker, owner);
        changed |= ClearIfMatch(ref hud, owner);

        if (changed) Changed?.Invoke();
    }

    private static void Set<T>(ref T field, T value) where T : class
    {
        if (ReferenceEquals(field, value)) return;

        field = value;
        Changed?.Invoke();
    }

    private static bool ClearIfMatch<T>(ref T field, object owner) where T : class
    {
        if (!ReferenceEquals(field, owner)) return false;

        field = null;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pause = null;
        shiftFlow = null;
        clock = null;
        anxiety = null;
        tasks = null;
        battery = null;
        locationTracker = null;
        hud = null;
        Changed = null;
    }
}
