namespace ShiftHappens.UI
{
    public enum UISoundCue
    {
        Select,
        Confirm,
        Cancel,
        Toggle
    }

    public interface IUISoundFeedback
    {
        void Play(UISoundCue cue);
    }
}
