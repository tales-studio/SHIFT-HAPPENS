using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace ShiftHappens.Localization
{
    public static class Translations
    {
        public const string LanguagePrefsKey = "ShiftHappens.Language";

        public static event Action Changed;

        public static bool IsReady => LocalizationSettings.InitializationOperation.IsDone;

        public static string Get(LocalizedString text)
        {
            return CanTranslate(text) ? text.GetLocalizedString() : string.Empty;
        }

        public static string GetOr(LocalizedString text, string fallback)
        {
            return OrFallback(Get(text), fallback);
        }

        public static string Format(LocalizedString text, params object[] arguments)
        {
            return CanTranslate(text) ? text.GetLocalizedString(arguments) : string.Empty;
        }

        public static string FormatOr(LocalizedString text, string fallback, params object[] arguments)
        {
            return OrFallback(Format(text, arguments), fallback);
        }

        private static bool CanTranslate(LocalizedString text) => text != null && !text.IsEmpty && IsReady;

        private static string OrFallback(string translated, string fallback) => string.IsNullOrEmpty(translated) ? fallback : translated;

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
}
