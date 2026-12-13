using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;

public class ClockFormatSetting : CycleSetting
{
    [SerializeField] private LocalizedString twentyFourHourText;
    [SerializeField] private LocalizedString twelveHourText;

    protected override void OnEnable()
    {
        base.OnEnable();
        ClockSettings.Changed += Refresh;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ClockSettings.Changed -= Refresh;
    }

    protected override int OptionIndex => ClockSettings.TwelveHour ? 1 : 0;

    protected override int OptionCount => 2;

    protected override void Step(int direction) => ClockSettings.SetTwelveHour(!ClockSettings.TwelveHour);

    protected override string CurrentText() => Translations.Get(ClockSettings.TwelveHour ? twelveHourText : twentyFourHourText);
}
