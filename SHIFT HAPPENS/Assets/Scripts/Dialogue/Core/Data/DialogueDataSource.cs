using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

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

        public string LineAt(int index) => Localize(data.Lines[index].text);

        public string SpeakerAt(int index)
        {
            DialogueSpeaker speaker = data.Lines[index].speaker;
            return Localize(speaker != null ? speaker.displayName : data.speakerName);
        }

        public Sprite PortraitAt(int index)
        {
            DialogueSpeaker speaker = data.Lines[index].speaker;
            return speaker != null ? speaker.portrait : data.portrait;
        }

        private static string Localize(LocalizedString text)
        {
            if (text == null || text.IsEmpty || !LocalizationSettings.InitializationOperation.IsDone) return string.Empty;
            return text.GetLocalizedString();
        }
    }
}
