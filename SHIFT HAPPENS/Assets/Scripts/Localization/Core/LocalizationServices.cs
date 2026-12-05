using System;
using UnityEngine;

namespace ShiftHappens.Localization
{
    public static class LocalizationServices
    {
        private static ITextLocalizer text;
        private static UnityTextLocalizer fallback;

        public static event Action Changed;

        public static ITextLocalizer Text => text ?? Fallback();

        public static void RegisterText(ITextLocalizer service)
        {
            Detach();
            text = service;
            Attach();
            if (Text.IsReady) RaiseChanged();
        }

        public static void Unregister(object owner)
        {
            if (ReferenceEquals(text, owner)) RegisterText(null);
        }

        private static ITextLocalizer Fallback()
        {
            if (fallback != null) return fallback;

            fallback = new UnityTextLocalizer();
            fallback.Changed += HandleFallbackChanged;
            if (!fallback.IsReady) fallback.RaiseWhenReady();
            return fallback;
        }

        private static void Attach()
        {
            if (text != null) text.Changed += RaiseChanged;
        }

        private static void Detach()
        {
            if (text != null) text.Changed -= RaiseChanged;
        }

        private static void HandleFallbackChanged()
        {
            if (text == null) RaiseChanged();
        }

        private static void RaiseChanged() => Changed?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartFallback() => Fallback();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Detach();
            fallback?.Dispose();
            text = null;
            fallback = null;
            Changed = null;
        }
    }
}
