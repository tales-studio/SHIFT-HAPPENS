using System.Collections.Generic;

namespace ShiftHappens.Cutscenes
{
    public interface ISubtitleParser
    {
        bool CanParse(string text);
        IReadOnlyList<SubtitleCue> Parse(string text);
    }
}
