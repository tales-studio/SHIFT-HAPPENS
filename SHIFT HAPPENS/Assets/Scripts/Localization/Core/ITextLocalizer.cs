using System;
using UnityEngine.Localization;

namespace ShiftHappens.Localization
{
    public interface ITextLocalizer
    {
        event Action Changed;

        bool IsReady { get; }

        string Get(LocalizedString text);
        string Format(LocalizedString text, params object[] arguments);
    }
}
