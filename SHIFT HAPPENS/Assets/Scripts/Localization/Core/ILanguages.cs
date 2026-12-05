using System.Collections.Generic;

namespace ShiftHappens.Localization
{
    public interface ILanguages
    {
        IReadOnlyList<string> Available { get; }
        string Current { get; }

        void Set(string code);
        void Step(int direction);
    }
}
