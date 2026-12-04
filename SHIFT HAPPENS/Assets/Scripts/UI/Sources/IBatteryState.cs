public interface IBatteryState
{
    float ChargeNormalization { get; }
    float SwapNormalization { get; }
    bool IsEmpty { get; }
    bool IsLow { get; }
    bool IsSwapping { get; }
    bool IsShown { get; }
    bool IsLit { get; }
}
