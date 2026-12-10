using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;

namespace ShiftHappens.Locations.Baking
{
    [Serializable]
    public sealed class BakedMap
    {
        public float originX;
        public float originY;
        public float cellSize = 1f;
        public int boundsX;
        public int boundsY;
        public int width;
        public int height;
        public int floorCount;
        public int[] spaceRuns = Array.Empty<int>();
        public int[] floorRuns = Array.Empty<int>();
        public BakedSpace[] spaces = Array.Empty<BakedSpace>();
        public BakedConnection[] connections = Array.Empty<BakedConnection>();
        public BakedIssue[] issues = Array.Empty<BakedIssue>();
        public BakedOutline[] outlines = Array.Empty<BakedOutline>();

        public bool IsEmpty => width <= 0 || height <= 0;
        public CellRect Bounds => new CellRect(boundsX, boundsY, width, height);
        public CellLayout Layout => new CellLayout(originX, originY, cellSize > 0f ? cellSize : 1f);

        public static BakedMap From(GenerationResult result) => From(result.Map, result.Issues);

        public static BakedMap From(LocationMap map, IEnumerable<GenerationIssue> issues = null)
        {
            CellRect bounds = map.Bounds;
            var spaceValues = new int[bounds.Area];
            var floorValues = new int[bounds.Area];
            for (int index = 0; index < bounds.Area; index++)
            {
                Cell cell = bounds.CellAt(index);
                spaceValues[index] = map.SpaceAt(cell).Value;
                floorValues[index] = map.FloorAt(cell).Value;
            }

            return new BakedMap
            {
                originX = map.Layout.OriginX,
                originY = map.Layout.OriginY,
                cellSize = map.Layout.CellSize,
                boundsX = bounds.XMin,
                boundsY = bounds.YMin,
                width = bounds.Width,
                height = bounds.Height,
                floorCount = map.FloorCount,
                spaceRuns = RunLength.Encode(spaceValues),
                floorRuns = RunLength.Encode(floorValues),
                spaces = map.Spaces.Select(ToRecord).ToArray(),
                connections = map.Connections.Select(ToRecord).ToArray(),
                issues = (issues ?? Enumerable.Empty<GenerationIssue>()).Select(BakedIssue.From).ToArray(),
                outlines = map.Outlines.SelectMany(pair => pair.Value.Select(rect => BakedOutline.From(pair.Key, rect))).ToArray()
            };
        }

        public LocationMap ToMap()
        {
            CellRect bounds = Bounds;
            var grid = new SpaceGrid(bounds);
            int[] spaceValues = RunLength.Decode(spaceRuns, bounds.Area);
            int[] floorValues = RunLength.Decode(floorRuns, bounds.Area);
            var cells = Enumerable.Range(0, spaces.Length).Select(_ => new List<Cell>()).ToArray();

            for (int index = 0; index < bounds.Area; index++)
            {
                Cell cell = bounds.CellAt(index);
                grid.SetSpace(cell, new SpaceId(spaceValues[index]));
                grid.SetFloor(cell, new FloorId(floorValues[index]));
                if (spaceValues[index] >= 0 && spaceValues[index] < cells.Length) cells[spaceValues[index]].Add(cell);
            }

            var built = spaces.Select((record, i) => ToSpace(record, i, cells[i]));
            var outlineMap = (outlines ?? Array.Empty<BakedOutline>())
                .GroupBy(outline => new SpaceId(outline.space))
                .ToDictionary(group => group.Key, group => (IReadOnlyList<WorldRect>)group.Select(outline => outline.Rect).ToArray());
            return new LocationMap(Layout, grid, built, connections.Select(ToConnection), floorCount, outlineMap);
        }

        private static BakedSpace ToRecord(LocationSpace space) => new BakedSpace
        {
            floor = space.Floor.Value,
            kind = space.Kind,
            parent = space.Parent.Value,
            name = space.Name,
            key = space.Key.Value,
            typeId = space.Label.TypeId,
            labelStyle = space.Label.Style,
            labelNumber = space.Label.Number
        };

        private static BakedConnection ToRecord(Connection connection) => new BakedConnection
        {
            kind = connection.Kind,
            a = connection.A.Value,
            b = connection.B.Value,
            cellAX = connection.CellA.X,
            cellAY = connection.CellA.Y,
            cellBX = connection.CellB.X,
            cellBY = connection.CellB.Y,
            source = connection.Source,
            sourceId = connection.SourceId
        };

        private static LocationSpace ToSpace(BakedSpace record, int index, List<Cell> cells) =>
            new LocationSpace(
                new SpaceId(index),
                new FloorId(record.floor),
                record.kind,
                new SpaceId(record.parent),
                record.name,
                cells,
                new SpaceLabel(record.typeId, record.labelStyle, record.labelNumber),
                new SpaceKey(record.key));

        private static Connection ToConnection(BakedConnection record) =>
            new Connection(
                record.kind,
                new SpaceId(record.a),
                new SpaceId(record.b),
                new Cell(record.cellAX, record.cellAY),
                new Cell(record.cellBX, record.cellBY),
                record.source,
                record.sourceId);
    }

    [Serializable]
    public sealed class BakedSpace
    {
        public int floor;
        public SpaceKind kind;
        public int parent = -1;
        public string name;
        public int key = -1;
        public string typeId;
        public SpaceLabelStyle labelStyle;
        public int labelNumber;
    }

    [Serializable]
    public sealed class BakedConnection
    {
        public ConnectionKind kind;
        public int a;
        public int b;
        public int cellAX;
        public int cellAY;
        public int cellBX;
        public int cellBY;
        public int source = -1;
        public string sourceId = string.Empty;
    }

    [Serializable]
    public sealed class BakedOutline
    {
        public int space;
        public float xMin;
        public float yMin;
        public float xMax;
        public float yMax;

        public WorldRect Rect => new WorldRect(xMin, yMin, xMax, yMax);

        public static BakedOutline From(SpaceId space, WorldRect rect) =>
            new BakedOutline { space = space.Value, xMin = rect.XMin, yMin = rect.YMin, xMax = rect.XMax, yMax = rect.YMax };
    }

    [Serializable]
    public sealed class BakedIssue
    {
        public string message;
        public int cellX;
        public int cellY;

        public Cell Cell => new Cell(cellX, cellY);

        public static BakedIssue From(GenerationIssue issue) =>
            new BakedIssue { message = issue.Message, cellX = issue.Cell.X, cellY = issue.Cell.Y };

        public override string ToString() => $"{message} at {Cell}";
    }

    [Serializable]
    public sealed class BakedOverride
    {
        public int key = -1;
        public string generatedName;
        public string name;
        public string typeId;
        public bool overrideKind;
        public SpaceKind kind;

        public SpaceOverride ToOverride() =>
            new SpaceOverride(new SpaceKey(key), name, typeId, overrideKind ? kind : (SpaceKind?)null);

        public bool IsEmpty => string.IsNullOrEmpty(name) && string.IsNullOrEmpty(typeId) && !overrideKind;
    }
}
