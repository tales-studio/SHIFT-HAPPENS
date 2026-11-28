using System;
using UnityEngine;

public readonly struct LocationInfo : IEquatable<LocationInfo>
{
    public static readonly LocationInfo None = new LocationInfo(null);

    public LocationArea Area { get; }
    public bool HasArea { get; }
    public BuildingFloor Floor { get; }
    public string RoomName { get; }

    private LocationInfo(LocationArea area)
    {
        Area = area;
        HasArea = area != null;
        Floor = HasArea ? area.Floor : default;
        RoomName = HasArea ? area.DisplayName : null;
    }

    public static LocationInfo At(Vector2 point) => From(LocationArea.At(point));

    public static LocationInfo At(Vector2 point, BuildingFloor likelyFloor) => From(LocationArea.At(point, likelyFloor));

    private static LocationInfo From(LocationArea area)
    {
        return area != null ? new LocationInfo(area) : None;
    }

    public bool Equals(LocationInfo other)
    {
        return Area == other.Area && HasArea == other.HasArea && Floor == other.Floor && RoomName == other.RoomName;
    }

    public override bool Equals(object obj) => obj is LocationInfo other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Area, HasArea, Floor, RoomName);

    public static bool operator ==(LocationInfo left, LocationInfo right) => left.Equals(right);

    public static bool operator !=(LocationInfo left, LocationInfo right) => !left.Equals(right);
}
