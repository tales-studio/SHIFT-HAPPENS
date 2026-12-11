using ShiftHappens.Localization;
using ShiftHappens.UI;

public abstract class CycleSetting : CycleControl
{
    protected override void OnEnable()
    {
        Translations.Changed += Refresh;
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        Translations.Changed -= Refresh;
        base.OnDisable();
    }
}
