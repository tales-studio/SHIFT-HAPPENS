using System;
using System.Collections.Generic;
using UnityEngine;

public static class RealityViews
{
    private static readonly List<IRealityView> views = new List<IRealityView>();

    public static IReadOnlyList<IRealityView> All => views;

    public static event Action<IRealityView> Added;
    public static event Action<IRealityView> Removed;

    public static void Register(IRealityView view)
    {
        if (views.Contains(view)) return;

        views.Add(view);
        Added?.Invoke(view);
    }

    public static void Unregister(IRealityView view)
    {
        if (!views.Remove(view)) return;

        Removed?.Invoke(view);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        views.Clear();
        Added = null;
        Removed = null;
    }
}
