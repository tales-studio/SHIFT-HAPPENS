using System.Collections.Generic;

public interface ISubtitleParser
{
    bool CanParse(string text);
    IReadOnlyList<SubtitleCue> Parse(string text);
}
