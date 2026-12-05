namespace ShiftHappens.Locations.Naming
{
    public interface ISpaceNamer
    {
        RoomTypeInfo Choose(SpaceNameFacts facts);
        bool UsesHint(string key);
        RoomTypeInfo Find(string typeId);
    }
}
