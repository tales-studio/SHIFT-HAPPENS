namespace ShiftHappens.Sequences
{
    public interface ISnapshotSource
    {
        ISnapshot Capture();
    }
}
