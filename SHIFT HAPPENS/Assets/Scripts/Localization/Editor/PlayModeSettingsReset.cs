using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PlayModeSettingsReset
{
    static PlayModeSettingsReset()
    {
        EditorApplication.playModeStateChanged += HandlePlayModeChanged;
    }

    private static void HandlePlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode) return;

        PlayerPrefs.DeleteKey(Translations.LanguagePrefsKey);
        SubtitleSettings.ResetToDefaults();
    }
}
