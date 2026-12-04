using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "NewSpeaker", menuName = "Shift Happens/Dialogue Speaker")]
public class DialogueSpeaker : ScriptableObject
{
    public LocalizedString displayName;
    public Sprite portrait;
}
