using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftHappens.Cutscenes.Editor
{
    public static class SubtitleFileChecker
    {
        private const string MenuPath = "Assets/Shift Happens/Check Subtitle File";
        private const int MaxLines = 2;
        private const int MaxLineLength = 42;
        private const double MinDuration = 1.5;

        [MenuItem(MenuPath)]
        private static void Check()
        {
            TextAsset file = (TextAsset)Selection.activeObject;
            IReadOnlyList<SubtitleCue> cues = SubtitleParsers.Parse(file.text);

            StringBuilder list = new StringBuilder();
            List<string> warnings = new List<string>();

            for (int i = 0; i < cues.Count; i++)
            {
                SubtitleCue cue = cues[i];
                int number = i + 1;
                list.AppendLine(number + ". " + Stamp(cue.Start) + " - " + Stamp(cue.End) + "  " + cue.Text.Replace("\n", " / "));

                string[] lines = cue.Text.Split('\n');
                if (lines.Length > MaxLines) warnings.Add("Cue " + number + " has " + lines.Length + " lines (max " + MaxLines + ").");
                foreach (string line in lines)
                {
                    if (line.Length > MaxLineLength) warnings.Add("Cue " + number + " has a line of " + line.Length + " characters (max " + MaxLineLength + ").");
                }
                if (cue.Duration < MinDuration) warnings.Add("Cue " + number + " is on screen for " + cue.Duration.ToString("0.00") + "s (min " + MinDuration + "s).");
                if (i > 0 && cue.Start < cues[i - 1].End) warnings.Add("Cue " + number + " starts before cue " + i + " ends.");
            }

            string header = "SubtitleFileChecker: " + file.name + " has " + cues.Count + " cues and " + warnings.Count + " warnings.";
            string report = header + "\n\n" + string.Join("\n", warnings) + (warnings.Count > 0 ? "\n\n" : string.Empty) + list;

            if (cues.Count == 0 || warnings.Count > 0) Debug.LogWarning(report, file);
            else Debug.Log(report, file);
        }

        [MenuItem(MenuPath, true)]
        private static bool CanCheck()
        {
            return Selection.activeObject is TextAsset;
        }

        private static string Stamp(double seconds)
        {
            return TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss\.fff");
        }
    }
}
