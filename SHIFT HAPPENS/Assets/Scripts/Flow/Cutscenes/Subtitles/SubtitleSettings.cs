using System;
using UnityEngine;

public enum SubtitleSize
{
    Small,
    Medium,
    Large
}

public static class SubtitleSettings
{
    private const string EnabledKey = "ShiftHappens.Subtitles.Enabled";
    private const string SizeKey = "ShiftHappens.Subtitles.Size";
    private const SubtitleSize DefaultSize = SubtitleSize.Medium;

    public static event Action Changed;

    public static bool Enabled => PlayerPrefs.GetInt(EnabledKey, 1) == 1;

    public static SubtitleSize Size => (SubtitleSize)PlayerPrefs.GetInt(SizeKey, (int)DefaultSize);

    public static void SetEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);
        Save();
    }

    public static void SetSize(SubtitleSize size)
    {
        PlayerPrefs.SetInt(SizeKey, (int)size);
        Save();
    }

    public static void ResetToDefaults()
    {
        PlayerPrefs.DeleteKey(EnabledKey);
        PlayerPrefs.DeleteKey(SizeKey);
        PlayerPrefs.Save();
    }

    private static void Save()
    {
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Changed = null;
}
