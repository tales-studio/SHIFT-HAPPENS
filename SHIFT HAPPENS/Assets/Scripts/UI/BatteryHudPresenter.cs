using UnityEngine;

public readonly struct BatteryHudState
{
    public readonly int LitBars;
    public readonly bool IsLow;
    public readonly bool IsEmpty;
    public readonly bool IsLevelChanging;
    public readonly bool ShouldShow;

    public BatteryHudState(int litBars, bool isLow, bool isEmpty, bool isLevelChanging, bool shouldShow)
    {
        LitBars = litBars;
        IsLow = isLow;
        IsEmpty = isEmpty;
        IsLevelChanging = isLevelChanging;
        ShouldShow = shouldShow;
    }

    public bool HasSameDiscreteState(in BatteryHudState other)
    {
        return LitBars == other.LitBars && IsLow == other.IsLow && IsEmpty == other.IsEmpty;
    }
}

public sealed class BatteryHudPresenter
{
    private BatteryHudState lastDiscreteState = new BatteryHudState(-1, false, false, false, false);
    private bool hasShownDiscrete;

    public BatteryHudState Evaluate(IBatteryState battery, int barCount)
    {
        if (battery == null) return default;

        float level = battery.IsSwapping ? battery.SwapNormalization : battery.ChargeNormalization;
        int litBars = Mathf.CeilToInt(level * barCount);
        bool isLow = battery.IsLow && !battery.IsSwapping;
        bool isEmpty = battery.IsEmpty && !battery.IsSwapping;
        bool isLevelChanging = battery.IsLit || battery.IsSwapping;

        return new BatteryHudState(litBars, isLow, isEmpty, isLevelChanging, battery.IsShown);
    }

    public bool ConsumeDiscreteChange(in BatteryHudState state)
    {
        if (hasShownDiscrete && state.HasSameDiscreteState(in lastDiscreteState)) return false;

        hasShownDiscrete = true;
        lastDiscreteState = state;
        return true;
    }

    public void Reset()
    {
        hasShownDiscrete = false;
        lastDiscreteState = new BatteryHudState(-1, false, false, false, false);
    }
}
