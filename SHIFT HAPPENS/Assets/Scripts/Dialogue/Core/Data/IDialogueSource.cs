using UnityEngine;

namespace ShiftHappens.Dialogue
{
    public interface IDialogueSource
    {
        int LineCount { get; }

        string LineAt(int index);
        string SpeakerAt(int index);
        Sprite PortraitAt(int index);
    }
}
