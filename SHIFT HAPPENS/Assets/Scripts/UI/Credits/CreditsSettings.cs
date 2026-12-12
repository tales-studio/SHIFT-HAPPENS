using UnityEngine;

public static class CreditsSettings
{
    private const string AutoScrollKey = "ShiftHappens.Credits.AutoScroll";

    public static bool AutoScroll => PlayerPrefs.GetInt(AutoScrollKey, 1) == 1;

    public static void SetAutoScroll(bool enabled)
    {
        PlayerPrefs.SetInt(AutoScrollKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
