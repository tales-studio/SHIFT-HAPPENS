using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using ShiftHappens.Localization;

public class LanguageSetting : CycleSetting
{
    [SerializeField] private LocalizedString languageName;

    protected override void Step(int direction)
    {
        if (!Translations.IsReady) return;

        List<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
        if (locales.Count < 2) return;

        int current = locales.IndexOf(LocalizationSettings.SelectedLocale);
        int next = (current + direction + locales.Count) % locales.Count;
        LocalizationSettings.SelectedLocale = locales[next];
    }

    protected override string CurrentText() => Translations.Get(languageName);
}
