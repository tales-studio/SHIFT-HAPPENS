using System;
using UnityEngine.Localization;

namespace ShiftHappens.Dialogue
{
    [Serializable]
    public struct DialogueLine
    {
        public DialogueSpeaker speaker;
        public LocalizedString text;
    }
}
