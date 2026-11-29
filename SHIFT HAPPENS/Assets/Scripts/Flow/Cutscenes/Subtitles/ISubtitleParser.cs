using System.Collections.Generic;

public interface ISubtitleParser
{
    IReadOnlyList<SubtitleCue> Parse(string text);
}
