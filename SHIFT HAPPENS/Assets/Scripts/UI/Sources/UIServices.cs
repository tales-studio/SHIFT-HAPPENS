using UnityEngine;

public static class UIServices
{
    private static IPauseService pause;
    private static IClockSource clock;
    private static IAnxietySource anxiety;
    private static ITaskEvents tasks;
    private static IBatteryState battery;
    private static IHudInput hud;

    public static IPauseService Pause => pause;
    public static IClockSource Clock => clock;
    public static IAnxietySource Anxiety => anxiety;
    public static ITaskEvents Tasks => tasks;
    public static IBatteryState Battery => battery;
    public static IHudInput Hud => hud ?? NullHudInput.Instance;

    public static void Register(IPauseService service) => pause = service;
    public static void Register(IClockSource source) => clock = source;
    public static void Register(IAnxietySource source) => anxiety = source;
    public static void Register(ITaskEvents source) => tasks = source;
    public static void Register(IBatteryState source) => battery = source;
    public static void Register(IHudInput source) => hud = source;

    public static void Unregister(object owner)
    {
        if (ReferenceEquals(pause, owner)) pause = null;
        if (ReferenceEquals(clock, owner)) clock = null;
        if (ReferenceEquals(anxiety, owner)) anxiety = null;
        if (ReferenceEquals(tasks, owner)) tasks = null;
        if (ReferenceEquals(battery, owner)) battery = null;
        if (ReferenceEquals(hud, owner)) hud = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pause = null;
        clock = null;
        anxiety = null;
        tasks = null;
        battery = null;
        hud = null;
    }
}
