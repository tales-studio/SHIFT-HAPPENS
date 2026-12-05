using ShiftHappens.Localization;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine.Localization;

public static class SpaceNames
{
    private static LocationSetup Setup => LocationSetup.Active;

    public static string Floor(FloorId floor)
    {
        LocalizedString text = Setup != null ? Setup.FloorName(floor.Value) : null;
        return Translations.GetOr(text, floor.IsValid ? $"Floor {floor.Value}" : string.Empty);
    }

    public static string Of(SpaceId id) => LocationServices.IsAvailable ? Of(LocationServices.Map.Get(id)) : string.Empty;

    public static string Of(LocationSpace space)
    {
        if (space == null) return string.Empty;

        switch (space.Label.Style)
        {
            case SpaceLabelStyle.None:
            case SpaceLabelStyle.Custom:
                return Custom(space.Name);
            case SpaceLabelStyle.Part:
                return PartName(space);
            default:
                return TypeName(space.Label, space.Name);
        }
    }

    private static string Custom(string name) => Translations.GetOr(Setup != null ? Setup.CustomName(name) : null, name);

    private static string TypeName(SpaceLabel label, string fallback)
    {
        RoomType type = FindType(label.TypeId);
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

    private static string PartName(LocationSpace part)
    {
        RoomType type = FindType(part.Label.TypeId);
        if (type == null || !LocationServices.IsAvailable) return part.Name;

        string room = Of(LocationServices.Map.Get(part.Parent));
        string area = part.Label.Number > 0 ? $"{BaseName(type)} {part.Label.Number}" : BaseName(type);
        LocalizedString format = Setup != null ? Setup.PartFormat : null;
        return Translations.FormatOr(format, $"{room} {area}", room, area);
    }

    private static string BaseName(RoomType type) => Translations.GetOr(type.LocalizedName, type.DisplayName);

    private static RoomType FindType(string id) => Setup != null && !string.IsNullOrEmpty(id) ? Setup.FindType(id) : null;
}
