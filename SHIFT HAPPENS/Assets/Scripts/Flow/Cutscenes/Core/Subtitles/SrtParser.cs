using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ShiftHappens.Cutscenes
{
    public class SrtParser : ISubtitleParser
    {
        private const int TimingSearchLines = 2;

        private static readonly Regex TimingPattern = new Regex(@"^\s*(\d+):(\d{2}):(\d{2})[,.](\d{1,3})\s*-->\s*(\d+):(\d{2}):(\d{2})[,.](\d{1,3})");
        private static readonly Regex BlankLinePattern = new Regex(@"\n[ \t]*\n");
        private static readonly Regex OverrideTagPattern = new Regex(@"\{\\[^}]*\}");
        private static readonly Regex DetectPattern = new Regex(@"^\s*\d+:\d{2}:\d{2}[,.]\d{1,3}\s*-->", RegexOptions.Multiline);

        public bool CanParse(string text) => !string.IsNullOrEmpty(text) && DetectPattern.IsMatch(text);

        public IReadOnlyList<SubtitleCue> Parse(string text)
        {
            List<SubtitleCue> cues = new List<SubtitleCue>();
            if (string.IsNullOrEmpty(text)) return cues;

            foreach (string block in BlankLinePattern.Split(Normalize(text)))
            {
                if (TryParseBlock(block, out SubtitleCue cue)) cues.Add(cue);
            }

            cues.Sort((a, b) => a.Start.CompareTo(b.Start));
            return cues;
        }

        private static string Normalize(string text)
        {
            return text.TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n');
        }

        private static bool TryParseBlock(string block, out SubtitleCue cue)
        {
            cue = default;

            string[] lines = block.Trim('\n').Split('\n');
            int timingIndex = FindTimingLine(lines);
            if (timingIndex < 0) return false;

            Match match = TimingPattern.Match(lines[timingIndex]);
            double start = Seconds(match, 1);
            double end = Seconds(match, 5);
            string body = JoinText(lines, timingIndex + 1);
            if (end <= start || body.Length == 0) return false;

            cue = new SubtitleCue(start, end, body);
            return true;
        }

        private static int FindTimingLine(string[] lines)
        {
            for (int i = 0; i < lines.Length && i < TimingSearchLines; i++)
            {
                if (TimingPattern.IsMatch(lines[i])) return i;
            }
            return -1;
        }

        private static double Seconds(Match match, int firstGroup)
        {
            int hours = Number(match, firstGroup);
            int minutes = Number(match, firstGroup + 1);
            int seconds = Number(match, firstGroup + 2);
            int milliseconds = int.Parse(match.Groups[firstGroup + 3].Value.PadRight(3, '0'), CultureInfo.InvariantCulture);
            return hours * 3600 + minutes * 60 + seconds + milliseconds / 1000.0;
        }

        private static int Number(Match match, int group)
        {
            return int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
        }

        private static string JoinText(string[] lines, int from)
        {
            List<string> textLines = new List<string>();
            for (int i = from; i < lines.Length; i++)
            {
                string line = OverrideTagPattern.Replace(lines[i], string.Empty).Trim();
                if (line.Length > 0) textLines.Add(line);
            }
            return string.Join("\n", textLines);
        }
    }
}
