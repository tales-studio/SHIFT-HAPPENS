using ShiftHappens.UI;

public sealed class AudioUISoundBridge : IUISoundFeedback
{
    public void Play(UISoundCue cue)
    {
        AudioServices.Sfx.Play(MapCue(cue));
    }

    private static SoundId MapCue(UISoundCue cue)
    {
        switch (cue)
        {
            case UISoundCue.Confirm:
            case UISoundCue.Toggle:
                return SoundId.UIConfirm;
            default:
                return SoundId.UISelect;
        }
    }
}
