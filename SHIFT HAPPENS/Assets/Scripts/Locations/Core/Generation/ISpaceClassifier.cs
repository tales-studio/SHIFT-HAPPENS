namespace ShiftHappens.Locations.Generation
{
    public interface ISpaceClassifier
    {
        SpaceKind Classify(SpaceFacts facts);
    }
}
