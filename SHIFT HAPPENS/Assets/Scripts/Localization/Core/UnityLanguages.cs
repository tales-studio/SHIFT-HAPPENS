using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ShiftHappens.Localization
{
    public sealed class UnityLanguages : ILanguages
    {
        private static bool IsReady => LocalizationSettings.InitializationOperation.IsDone;

        private static List<Locale> Locales => LocalizationSettings.AvailableLocales.Locales;

        private static Locale Selected => IsReady ? LocalizationSettings.SelectedLocale : null;

        public IReadOnlyList<string> Available => IsReady ? Codes() : new List<string>();

        public string Current => Selected != null ? Selected.Identifier.Code : string.Empty;

        public void Set(string code)
        {
            if (!IsReady || string.IsNullOrEmpty(code)) return;

            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale != null) LocalizationSettings.SelectedLocale = locale;
        }

        public void Step(int direction)
        {
            if (!IsReady || Locales.Count < 2) return;

            int current = Locales.IndexOf(Selected);
            int next = ((current + direction) % Locales.Count + Locales.Count) % Locales.Count;
            LocalizationSettings.SelectedLocale = Locales[next];
        }

        private static List<string> Codes()
        {
            List<string> codes = new List<string>();
            foreach (Locale locale in Locales) codes.Add(locale.Identifier.Code);
            return codes;
        }
    }
}
