public readonly struct NPCDestinationTarget
{
    public readonly NPCSpotKind Spot;
    public readonly string RoomTypeId;

    private NPCDestinationTarget(NPCSpotKind spot, string roomTypeId)
    {
        Spot = spot;
        RoomTypeId = roomTypeId ?? string.Empty;
    }

    public static NPCDestinationTarget Room(RoomType type) => new NPCDestinationTarget(NPCSpotKind.Room, type != null ? type.Id : string.Empty);

    public static NPCDestinationTarget Room(string typeId) => new NPCDestinationTarget(NPCSpotKind.Room, typeId);

    public static NPCDestinationTarget At(NPCSpotKind spot) => new NPCDestinationTarget(spot, string.Empty);

    public override string ToString() => Spot == NPCSpotKind.Room ? RoomTypeId : Spot.ToString();
}
