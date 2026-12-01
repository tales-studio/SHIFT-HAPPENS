using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class Translations
{
    public const string LanguagePrefsKey = "ShiftHappens.Language";

    public static event Action Changed;

    public static bool IsReady => LocalizationSettings.InitializationOperation.IsDone;

    public static string Get(LocalizedString text)
    {
        if (text == null || text.IsEmpty || !IsReady) return string.Empty;
        return text.GetLocalizedString();
    }

    public static string GetOr(LocalizedString text, string fallback)
    {
        string translated = Get(text);
        return string.IsNullOrEmpty(translated) ? fallback : translated;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        RaiseWhenReady();
    }

    private static void HandleLocaleChanged(Locale locale) => RaiseWhenReady();

    private static void RaiseWhenReady()
    {
        AsyncOperationHandle<LocalizationSettings> operation = LocalizationSettings.InitializationOperation;
        if (operation.IsDone) Raise();
        else operation.Completed += _ => Raise();
    }

    private static void Raise() => Changed?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Changed = null;
}
