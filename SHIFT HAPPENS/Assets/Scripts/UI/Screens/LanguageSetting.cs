using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;

public class LanguageSetting : CycleSetting
{
    [SerializeField] private LocalizedString languageName;

    protected override int OptionIndex
    {
        get
        {
            ILanguages languages = LocalizationServices.Languages;
            IReadOnlyList<string> available = languages.Available;
            for (int i = 0; i < available.Count; i++)
                if (available[i] == languages.Current) return i;
            return -1;
        }
    }

    protected override int OptionCount => LocalizationServices.Languages.Available.Count;

    protected override void Step(int direction) => LocalizationServices.Languages.Step(direction);

    protected override string CurrentText() => Translations.Get(languageName);
}
