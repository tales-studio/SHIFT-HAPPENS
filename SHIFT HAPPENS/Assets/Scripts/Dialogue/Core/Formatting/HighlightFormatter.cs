using System.Text.RegularExpressions;
using UnityEngine;

namespace ShiftHappens.Dialogue
{
    public sealed class HighlightFormatter : ILineFormatter
    {
        public const string Marker = "*";

        private static readonly Regex HighlightPattern = new Regex(@"\*(.+?)\*");

        private readonly string replacement;

        public HighlightFormatter(Color color)
        {
            replacement = "<color=#" + ColorUtility.ToHtmlStringRGBA(color) + ">$1</color>";
        }

        public string Format(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;

            return HighlightPattern.Replace(line, replacement);
        }
    }
}
