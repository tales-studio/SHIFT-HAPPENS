using UnityEditor;

[InitializeOnLoad]
public static class SubtitlePlayModeReset
{
    static SubtitlePlayModeReset()
    {
        EditorApplication.playModeStateChanged += HandlePlayModeChanged;
    }

    private static void HandlePlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) SubtitleSettings.ResetToDefaults();
    }
}