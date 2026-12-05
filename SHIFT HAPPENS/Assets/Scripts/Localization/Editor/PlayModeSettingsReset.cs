using UnityEditor;
using UnityEngine;
using ShiftHappens.Localization;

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
