public enum AudioChannel
{
    Master,
    Music,
    Sfx,
    UI
}

public static class AudioChannelExtensions
{
    public static AudioChannel ToChannel(this AudioBus bus)
    {
        switch (bus)
        {
            case AudioBus.Music: return AudioChannel.Music;
            case AudioBus.UI: return AudioChannel.UI;
            default: return AudioChannel.Sfx;
        }
    }
}
