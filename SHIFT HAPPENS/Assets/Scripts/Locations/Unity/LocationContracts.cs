using System.Collections.Generic;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Naming;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShiftHappens.Locations.Unity
{
    public enum RoomTypeRole
    {
        Normal,
        HallwayFallback,
        RoomFallback
    }

    public readonly struct RoomTypeEntry
    {
        public readonly string Id;
        public readonly RoomTypeRole Role;
        public readonly RoomTypeInfo Info;

        public RoomTypeEntry(string id, RoomTypeRole role, RoomTypeInfo info)
        {
            Id = id ?? string.Empty;
            Role = role;
            Info = info;
        }
    }

    public interface ILocationSetupTarget : ILocationBakeHolder
    {
        GameObject GameObject { get; }
        LocationOverrides Overrides { get; }
        Tilemap FloorTilemap { get; }
        IReadOnlyList<Tilemap> WallTilemaps { get; }
        IReadOnlyList<TileBase> WallTiles { get; }
        IReadOnlyList<TileBase> IgnoredFloorTiles { get; }
        float CellSize { get; }
        int MarginTiles { get; }
        int MaxDoorGrow { get; }
        GenerationSettings Settings { get; }
    }

    public interface ILocationConnectorSource
    {
        List<Connector> CollectConnectors(ILocationSetupTarget setup, CellLayout layout, ICellSource cells);
        List<Collider2D> CollectBlockingTriggers(ILocationSetupTarget setup);
    }

    public interface ILocationHintSource
    {
        List<Hint> CollectHints(ILocationSetupTarget setup, CellLayout layout);
        List<Collider2D> CollectObstacles(ILocationSetupTarget setup);
    }

    public interface IRoomTypeSource
    {
        List<RoomTypeEntry> CollectRoomTypes();
    }

    public interface ILocationWallCoverSource
    {
        IReadOnlyList<SpriteRenderer> CollectWallCovers(ILocationSetupTarget setup);
    }
}
