using System;
using UnityEngine.Localization;

namespace ShiftHappens.Localization
{
    public static class Translations
    {
        public const string LanguagePrefsKey = "ShiftHappens.Language";

        public static event Action Changed
        {
            add => LocalizationServices.Changed += value;
            remove => LocalizationServices.Changed -= value;
        }

        public static bool IsReady => LocalizationServices.Text.IsReady;

        public static string Get(LocalizedString text) => LocalizationServices.Text.Get(text);

        public static string GetOr(LocalizedString text, string fallback) => OrFallback(Get(text), fallback);

        public static string Format(LocalizedString text, params object[] arguments) => LocalizationServices.Text.Format(text, arguments);

        public static string FormatOr(LocalizedString text, string fallback, params object[] arguments) => OrFallback(Format(text, arguments), fallback);

        private static string OrFallback(string translated, string fallback) => string.IsNullOrEmpty(translated) ? fallback : translated;
    }
}
