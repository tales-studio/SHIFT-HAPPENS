using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Identity;

namespace ShiftHappens.Locations.Generation
{
    public sealed class GenerationInput
    {
        public GenerationInput(
            ICellSource cells,
            IReadOnlyList<Connector> connectors = null,
            IReadOnlyList<AuthoredSpace> authoredSpaces = null,
            IReadOnlyList<Hint> hints = null,
            GenerationSettings settings = null,
            IdentitySnapshot previous = null,
            OverrideData overrides = null)
        {
            Cells = cells ?? throw new ArgumentNullException(nameof(cells));
            Connectors = connectors ?? Array.Empty<Connector>();
            AuthoredSpaces = authoredSpaces ?? Array.Empty<AuthoredSpace>();
            Hints = hints ?? Array.Empty<Hint>();
            Settings = settings ?? GenerationSettings.Default;
            Previous = previous ?? IdentitySnapshot.Empty;
            Overrides = overrides ?? OverrideData.Empty;
        }

        public ICellSource Cells { get; }
        public IReadOnlyList<Connector> Connectors { get; }
        public IReadOnlyList<AuthoredSpace> AuthoredSpaces { get; }
        public IReadOnlyList<Hint> Hints { get; }
        public GenerationSettings Settings { get; }
        public IdentitySnapshot Previous { get; }
        public OverrideData Overrides { get; }
    }

    public sealed class GenerationSettings
    {
        public static readonly GenerationSettings Default = new GenerationSettings();

        public GenerationSettings(int minFloorArea = 1, int minSpaceArea = 1, float minIdentityOverlap = 0.5f, int minRoomArea = 0, bool dropOutsideFloors = false, int subAreaErosion = 0, int minSubAreaCore = 16)
        {
            MinFloorArea = Math.Max(1, minFloorArea);
            MinSpaceArea = Math.Max(1, minSpaceArea);
            MinIdentityOverlap = Math.Clamp(minIdentityOverlap, 0.01f, 1f);
            MinRoomArea = Math.Max(0, minRoomArea);
            DropOutsideFloors = dropOutsideFloors;
            SubAreaErosion = Math.Max(0, subAreaErosion);
            MinSubAreaCore = Math.Max(1, minSubAreaCore);
        }

        public int MinFloorArea { get; }
        public int MinSpaceArea { get; }
        public float MinIdentityOverlap { get; }
        public int MinRoomArea { get; }
        public bool DropOutsideFloors { get; }
        public int SubAreaErosion { get; }
        public int MinSubAreaCore { get; }
    }

    public interface ICellSource
    {
        CellLayout Layout { get; }
        CellRect Bounds { get; }

        bool IsWalkable(Cell cell);
        bool IsVoid(Cell cell);
    }

    public sealed class MaskedCellSource : ICellSource
    {
        private readonly ICellSource inner;
        private readonly CellRect[] excluded;

        public MaskedCellSource(ICellSource inner, IEnumerable<CellRect> excluded)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.excluded = (excluded ?? Enumerable.Empty<CellRect>()).ToArray();
        }

        public CellLayout Layout => inner.Layout;
        public CellRect Bounds => inner.Bounds;

        public bool IsWalkable(Cell cell) => inner.IsWalkable(cell) && !IsExcluded(cell);

        public bool IsVoid(Cell cell) => inner.IsVoid(cell);

        private bool IsExcluded(Cell cell)
        {
            foreach (CellRect rect in excluded)
            {
                if (rect.Contains(cell)) return true;
            }
            return false;
        }
    }

    public readonly struct Connector
    {
        public readonly ConnectionKind Kind;
        public readonly CellRect Area;
        public readonly Cell CellA;
        public readonly Cell CellB;

        private Connector(ConnectionKind kind, CellRect area, Cell cellA, Cell cellB)
        {
            Kind = kind;
            Area = area;
            CellA = cellA;
            CellB = cellB;
        }

        public bool BlocksSpaces => Kind == ConnectionKind.Door;

        public static Connector Door(CellRect area) =>
            new Connector(ConnectionKind.Door, area, default, default);

        public static Connector Stair(Cell cellA, Cell cellB) =>
            new Connector(ConnectionKind.Stair, CellRect.Empty, cellA, cellB);
    }

    public readonly struct AuthoredSpace
    {
        public readonly CellRect Area;
        public readonly string Name;
        public readonly bool FollowsParentName;

        public AuthoredSpace(CellRect area, string name, bool followsParentName = false)
        {
            Area = area;
            Name = name ?? string.Empty;
            FollowsParentName = followsParentName;
        }
    }

    public readonly struct Hint
    {
        public readonly Cell Cell;
        public readonly string Key;

        public Hint(Cell cell, string key)
        {
            Cell = cell;
            Key = key ?? string.Empty;
        }
    }
}
