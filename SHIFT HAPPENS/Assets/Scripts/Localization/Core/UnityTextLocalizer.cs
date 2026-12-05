using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace ShiftHappens.Localization
{
    public sealed class UnityTextLocalizer : ITextLocalizer, IDisposable
    {
        public event Action Changed;

        public bool IsReady => LocalizationSettings.InitializationOperation.IsDone;

        public UnityTextLocalizer()
        {
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        }

        public void Dispose()
        {
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
            Changed = null;
        }

        public string Get(LocalizedString text)
        {
            return CanTranslate(text) ? text.GetLocalizedString() : string.Empty;
        }

        public string Format(LocalizedString text, params object[] arguments)
        {
            return CanTranslate(text) ? text.GetLocalizedString(arguments) : string.Empty;
        }

        public void RaiseWhenReady()
        {
            AsyncOperationHandle<LocalizationSettings> operation = LocalizationSettings.InitializationOperation;
            if (operation.IsDone) Raise();
            else operation.Completed += _ => Raise();
        }

        private bool CanTranslate(LocalizedString text) => text != null && !text.IsEmpty && IsReady;

        private void HandleLocaleChanged(Locale locale) => RaiseWhenReady();

        private void Raise() => Changed?.Invoke();
    }
}
