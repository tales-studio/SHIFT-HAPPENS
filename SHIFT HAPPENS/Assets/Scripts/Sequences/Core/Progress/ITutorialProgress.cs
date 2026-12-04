namespace ShiftHappens.Sequences
{
    public interface ITutorialProgress
    {
        bool HasSeen { get; }

        void MarkSeen();
        void Reset();
    }
}
