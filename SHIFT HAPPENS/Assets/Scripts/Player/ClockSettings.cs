using System;
using ShiftHappens.Localization;
using UnityEngine;

public static class ClockSettings
{
    private const string TwelveHourKey = "ShiftHappens.Clock.TwelveHour";
    private const string ChosenForLanguageKey = "ShiftHappens.Clock.Language";
    private const string TwelveHourLanguage = "en";

    public static event Action Changed;

    private static string CurrentLanguage => LocalizationServices.Languages.Current ?? string.Empty;

    private static bool LanguageUsesTwelveHour => CurrentLanguage.StartsWith(TwelveHourLanguage, StringComparison.OrdinalIgnoreCase);

    private static bool HasChoiceForCurrentLanguage =>
        PlayerPrefs.HasKey(TwelveHourKey) && PlayerPrefs.GetString(ChosenForLanguageKey, string.Empty) == CurrentLanguage;

    public static bool TwelveHour => HasChoiceForCurrentLanguage ? PlayerPrefs.GetInt(TwelveHourKey) == 1 : LanguageUsesTwelveHour;

    public static void SetTwelveHour(bool twelveHour)
    {
        PlayerPrefs.SetInt(TwelveHourKey, twelveHour ? 1 : 0);
        PlayerPrefs.SetString(ChosenForLanguageKey, CurrentLanguage);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static string Format(int hour, int minute)
    {
        if (!TwelveHour) return $"{hour:00}:{minute:00}";

        int displayHour = hour % 12 == 0 ? 12 : hour % 12;
        string suffix = hour < 12 ? "AM" : "PM";
        return $"{displayHour}:{minute:00} {suffix}";
    }

    private static void HandleLanguageChanged() => Changed?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Changed = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void FollowLanguage() => Translations.Changed += HandleLanguageChanged;
}
