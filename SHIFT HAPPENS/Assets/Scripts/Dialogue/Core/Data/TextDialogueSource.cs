using System;
using UnityEngine;

namespace ShiftHappens.Dialogue
{
    public sealed class TextDialogueSource : IDialogueSource
    {
        private readonly Func<string> speaker;
        private readonly Func<string>[] lines;

        public TextDialogueSource(Func<string> speaker, params Func<string>[] lines)
        {
            this.speaker = speaker;
            this.lines = lines ?? Array.Empty<Func<string>>();
        }

        public int LineCount => lines.Length;

        public string LineAt(int index) => lines[index]();

        public string SpeakerAt(int index) => speaker != null ? speaker() : string.Empty;

        public Sprite PortraitAt(int index) => null;
    }
}
