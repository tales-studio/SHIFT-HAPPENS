using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Shift Happens/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    public LocalizedString speakerName;
    public Sprite portrait;
    public LocalizedString[] lines = new LocalizedString[0];
    public LocalizedString[] webLines = new LocalizedString[0];

    public LocalizedString[] Lines => UsesWebLines ? webLines : lines;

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
