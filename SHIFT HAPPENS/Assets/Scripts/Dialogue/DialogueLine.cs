using System;
using UnityEngine.Localization;

[Serializable]
public struct DialogueLine
{
    public DialogueSpeaker speaker;
    public LocalizedString text;
}
