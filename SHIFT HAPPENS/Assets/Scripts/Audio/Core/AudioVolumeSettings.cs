using System;
using UnityEngine;

[Serializable]
public class AudioVolumeSettings
{
    private const string Prefix = "ShiftHappens.Audio.";
    private const string SavedKey = Prefix + "Saved";
    private const string MasterKey = Prefix + "Master";
    private const string MusicOnKey = Prefix + "MusicOn";
    private const string MusicKey = Prefix + "Music";
    private const string SfxOnKey = Prefix + "SfxOn";
    private const string SfxKey = Prefix + "Sfx";
    private const string UiOnKey = Prefix + "UiOn";
    private const string UiKey = Prefix + "Ui";

    [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;

    [Space]
    [SerializeField] private bool musicEnabled = true;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.6f;

    [Space]
    [SerializeField] private bool sfxEnabled = true;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    [Space]
    [SerializeField] private bool uiEnabled = true;
    [SerializeField, Range(0f, 1f)] private float uiVolume = 0.8f;

    private bool[] enabledBeforeMute;

    public float GetVolume(AudioChannel channel)
    {
        switch (channel)
        {
            case AudioChannel.Music: return musicVolume;
            case AudioChannel.Sfx: return sfxVolume;
            case AudioChannel.UI: return uiVolume;
            default: return masterVolume;
        }
    }

    public void SetVolume(AudioChannel channel, float value)
    {
        value = Mathf.Clamp01(value);

        switch (channel)
        {
            case AudioChannel.Music: musicVolume = value; break;
            case AudioChannel.Sfx: sfxVolume = value; break;
            case AudioChannel.UI: uiVolume = value; break;
            default: masterVolume = value; break;
        }
    }

    public bool IsEnabled(AudioChannel channel)
    {
        switch (channel)
        {
            case AudioChannel.Music: return musicEnabled;
            case AudioChannel.Sfx: return sfxEnabled;
            case AudioChannel.UI: return uiEnabled;
            default: return musicEnabled || sfxEnabled || uiEnabled;
        }
    }

    public void SetEnabled(AudioChannel channel, bool enabled)
    {
        switch (channel)
        {
            case AudioChannel.Music: musicEnabled = enabled; break;
            case AudioChannel.Sfx: sfxEnabled = enabled; break;
            case AudioChannel.UI: uiEnabled = enabled; break;
            default: SetAllEnabled(enabled); break;
        }
    }

    public bool IsEnabled(AudioBus bus) => IsEnabled(bus.ToChannel());

    public float GetBusVolume(AudioBus bus) => IsEnabled(bus) ? masterVolume * GetVolume(bus.ToChannel()) : 0f;

    private void SetAllEnabled(bool enabled)
    {
        if (enabled) RestoreAfterMute();
        else MuteAll();
    }

    private void MuteAll()
    {
        if (IsEnabled(AudioChannel.Master)) enabledBeforeMute = new[] { musicEnabled, sfxEnabled, uiEnabled };

        musicEnabled = false;
        sfxEnabled = false;
        uiEnabled = false;
    }

    private void RestoreAfterMute()
    {
        bool restore = enabledBeforeMute != null && (enabledBeforeMute[0] || enabledBeforeMute[1] || enabledBeforeMute[2]);

        musicEnabled = !restore || enabledBeforeMute[0];
        sfxEnabled = !restore || enabledBeforeMute[1];
        uiEnabled = !restore || enabledBeforeMute[2];
        enabledBeforeMute = null;
    }

    public void Save()
    {
        PlayerPrefs.SetInt(SavedKey, 1);
        PlayerPrefs.SetFloat(MasterKey, masterVolume);
        PlayerPrefs.SetInt(MusicOnKey, musicEnabled ? 1 : 0);
        PlayerPrefs.SetFloat(MusicKey, musicVolume);
        PlayerPrefs.SetInt(SfxOnKey, sfxEnabled ? 1 : 0);
        PlayerPrefs.SetFloat(SfxKey, sfxVolume);
        PlayerPrefs.SetInt(UiOnKey, uiEnabled ? 1 : 0);
        PlayerPrefs.SetFloat(UiKey, uiVolume);
        PlayerPrefs.Save();
    }

    public bool Load()
    {
        if (!PlayerPrefs.HasKey(SavedKey)) return false;
        masterVolume = PlayerPrefs.GetFloat(MasterKey, masterVolume);
        musicEnabled = PlayerPrefs.GetInt(MusicOnKey, musicEnabled ? 1 : 0) == 1;
        musicVolume = PlayerPrefs.GetFloat(MusicKey, musicVolume);
        sfxEnabled = PlayerPrefs.GetInt(SfxOnKey, sfxEnabled ? 1 : 0) == 1;
        sfxVolume = PlayerPrefs.GetFloat(SfxKey, sfxVolume);
        uiEnabled = PlayerPrefs.GetInt(UiOnKey, uiEnabled ? 1 : 0) == 1;
        uiVolume = PlayerPrefs.GetFloat(UiKey, uiVolume);
        return true;
    }

    public static void ClearSaved()
    {
        PlayerPrefs.DeleteKey(SavedKey);
        PlayerPrefs.DeleteKey(MasterKey);
        PlayerPrefs.DeleteKey(MusicOnKey);
        PlayerPrefs.DeleteKey(MusicKey);
        PlayerPrefs.DeleteKey(SfxOnKey);
        PlayerPrefs.DeleteKey(SfxKey);
        PlayerPrefs.DeleteKey(UiOnKey);
        PlayerPrefs.DeleteKey(UiKey);
        PlayerPrefs.Save();
    }
}
