using UnityEngine;
using UnityEngine.Localization;

namespace ShiftHappens.Dialogue
{
    [CreateAssetMenu(fileName = "NewSpeaker", menuName = "Shift Happens/Dialogue Speaker")]
    public class DialogueSpeaker : ScriptableObject
    {
        public LocalizedString displayName;
        public Sprite portrait;
    }
}
