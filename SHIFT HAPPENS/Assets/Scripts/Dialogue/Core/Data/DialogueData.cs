using UnityEngine;
using UnityEngine.Localization;

namespace ShiftHappens.Dialogue
{
    [CreateAssetMenu(fileName = "NewDialogue", menuName = "Shift Happens/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        public LocalizedString speakerName;
        public Sprite portrait;
        public DialogueLine[] lines = new DialogueLine[0];
        public DialogueLine[] webLines = new DialogueLine[0];

        public DialogueLine[] Lines => UsesWebLines ? webLines : lines;

        private bool UsesWebLines => IsWebBuild() && webLines != null && webLines.Length > 0;

        private static bool IsWebBuild()
        {
    #if UNITY_WEBGL
            return true;
    #else
            return false;
    #endif
        }
    }
}
