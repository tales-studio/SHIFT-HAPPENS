using ShiftHappens.Localization;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine.Localization;

public static class SpaceNames
{
    public static string Floor(FloorId floor) => Floor(floor, LocationSetup.Active);

    public static string Floor(FloorId floor, LocationSetup setup)
    {
        LocalizedString text = setup != null ? setup.FloorName(floor.Value) : null;
        return Translations.GetOr(text, floor.IsValid ? $"Floor {floor.Value}" : string.Empty);
    }

    public static string Of(SpaceId id) =>
        Of(id, LocationServices.IsAvailable ? LocationServices.Map : null, LocationSetup.Active);

    public static string Of(SpaceId id, ILocationQuery map, LocationSetup setup = null) =>
        map != null ? Of(map.Get(id), map, setup ?? LocationSetup.Active) : string.Empty;

    public static string Of(LocationSpace space) =>
        Of(space, LocationServices.IsAvailable ? LocationServices.Map : null, LocationSetup.Active);

    public static string Of(LocationSpace space, ILocationQuery map, LocationSetup setup)
    {
        if (space == null) return string.Empty;

        LocationSetup activeSetup = setup ?? LocationSetup.Active;
        switch (space.Label.Style)
        {
            case SpaceLabelStyle.None:
            case SpaceLabelStyle.Custom:
                return Custom(space.Name, activeSetup);
            case SpaceLabelStyle.Part:
                return PartName(space, map, activeSetup);
            default:
                return TypeName(space.Label, space.Name, activeSetup);
        }
    }

    private static string Custom(string name, LocationSetup setup) =>
        Translations.GetOr(setup != null ? setup.CustomName(name) : null, name);

    private static string TypeName(SpaceLabel label, string fallback, LocationSetup setup)
    {
        RoomType type = FindType(label.TypeId, setup);
        if (type == null) return fallback;

        switch (label.Style)
        {
            case SpaceLabelStyle.Left:
                return Translations.GetOr(type.LocalizedLeftName, fallback);
            case SpaceLabelStyle.Right:
                return Translations.GetOr(type.LocalizedRightName, fallback);
            case SpaceLabelStyle.Numbered:
                return $"{BaseName(type)} {label.Number}";
            default:
                return Translations.GetOr(type.LocalizedName, fallback);
        }
    }

    private static string PartName(LocationSpace part, ILocationQuery map, LocationSetup setup)
    {
        RoomType type = FindType(part.Label.TypeId, setup);
        if (type == null || map == null) return part.Name;

        string room = Of(map.Get(part.Parent), map, setup);
        string area = part.Label.Number > 0 ? $"{BaseName(type)} {part.Label.Number}" : BaseName(type);
        LocalizedString format = setup != null ? setup.PartFormat : null;
        return Translations.FormatOr(format, $"{room} {area}", room, area);
    }

    private static string BaseName(RoomType type) => Translations.GetOr(type.LocalizedName, type.DisplayName);

    private static RoomType FindType(string id, LocationSetup setup) =>
        setup != null && !string.IsNullOrEmpty(id) ? setup.FindType(id) : null;
}