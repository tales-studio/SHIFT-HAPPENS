using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;

public class LanguageSetting : CycleSetting
{
    [SerializeField] private LocalizedString languageName;

    protected override void Step(int direction) => LocalizationServices.Languages.Step(direction);

    protected override string CurrentText() => Translations.Get(languageName);
}
