using UnityEditor;
using UnityEngine;
using ShiftHappens.Localization;

[InitializeOnLoad]
public static class LanguagePlayModeReset
{
    static LanguagePlayModeReset()
    {
        EditorApplication.playModeStateChanged += HandlePlayModeChanged;
    }

    private static void HandlePlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) PlayerPrefs.DeleteKey(Translations.LanguagePrefsKey);
    }
}