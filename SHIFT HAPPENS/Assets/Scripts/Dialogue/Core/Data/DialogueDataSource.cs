using ShiftHappens.Localization;
using UnityEngine;

namespace ShiftHappens.Dialogue
{
    public sealed class DialogueDataSource : IDialogueSource
    {
        private readonly DialogueData data;

        public DialogueDataSource(DialogueData data)
        {
            this.data = data;
        }

        public int LineCount => data.Lines != null ? data.Lines.Length : 0;

        public string LineAt(int index) => Translations.Get(data.Lines[index].text);

        public string SpeakerAt(int index)
        {
            DialogueSpeaker speaker = data.Lines[index].speaker;
            return Translations.Get(speaker != null ? speaker.displayName : data.speakerName);
        }

        public Sprite PortraitAt(int index)
        {
            DialogueSpeaker speaker = data.Lines[index].speaker;
            return speaker != null ? speaker.portrait : data.portrait;
        }
    }
}
