using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.Cutscenes
{
    public static class SubtitleParsers
    {
        private static readonly IReadOnlyList<SubtitleCue> NoCues = new SubtitleCue[0];

        private static List<ISubtitleParser> parsers = Defaults();

        public static void Register(ISubtitleParser parser)
        {
            if (parser != null && !parsers.Contains(parser)) parsers.Insert(0, parser);
        }

        public static ISubtitleParser For(string text) => parsers.Find(parser => parser.CanParse(text));

        public static IReadOnlyList<SubtitleCue> Parse(string text)
        {
            ISubtitleParser parser = For(text);
            return parser != null ? parser.Parse(text) : NoCues;
        }

        private static List<ISubtitleParser> Defaults() => new List<ISubtitleParser> { new SrtParser() };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => parsers = Defaults();
    }
}
