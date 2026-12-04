using System;

public interface IAudioVolumeService
{
    float GetVolume(AudioChannel channel);
    void SetVolume(AudioChannel channel, float value);

    bool IsEnabled(AudioChannel channel);
    void SetEnabled(AudioChannel channel, bool enabled);

    float GetBusVolume(AudioBus bus);

    event Action VolumeChanged;
}
