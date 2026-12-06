using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Baking;
using ShiftHappens.Locations.Shapes;
using ShiftHappens.Locations.Unity;
using UnityEngine;

namespace ShiftHappens.Locations.Editor
{
    public sealed class LocationOverlayCache
    {
        public readonly struct Area
        {
            public readonly Rect[] Rects;
            public readonly Color Color;
            public readonly Vector2 LabelPosition;
            public readonly string Label;

            public Area(Rect[] rects, Color color, Vector2 labelPosition, string label)
            {
                Rects = rects;
                Color = color;
                LabelPosition = labelPosition;
                Label = label;
            }
        }

        public readonly struct Link
        {
            public readonly Vector2 From;
            public readonly Vector2 To;
            public readonly ConnectionKind Kind;

            public Link(Vector2 from, Vector2 to, ConnectionKind kind)
            {
                From = from;
                To = to;
                Kind = kind;
            }
        }

        private LocationOverlayCache(LocationBake bake)
        {
            Bake = bake;
            BakedAt = bake.BakedAt;
        }

        public LocationBake Bake { get; }
        public string BakedAt { get; }
        public List<Area> Spaces { get; } = new List<Area>();
        public List<Area> WallOwners { get; } = new List<Area>();
        public List<Link> Links { get; } = new List<Link>();
        public List<(Vector2 position, string message)> Issues { get; } = new List<(Vector2, string)>();
        public List<Rect> Outlines { get; } = new List<Rect>();

        public bool IsFor(LocationBake bake) => bake == Bake && bake.BakedAt == BakedAt;

        public static LocationOverlayCache Build(LocationBake bake)
        {
            var cache = new LocationOverlayCache(bake);
            LocationMap map = bake.Map;
            CellLayout layout = map.Layout;

            foreach (LocationSpace space in map.Spaces) cache.Spaces.Add(AreaOf(layout, space.Cells, ColorOf(space.Key), LabelOf(space)));
            foreach (var owned in OwnedWalls(map)) cache.WallOwners.Add(AreaOf(layout, owned.Value, ColorOf(map.Get(owned.Key).Key), string.Empty));
            foreach (Connection connection in map.Connections)
            {
                cache.Links.Add(new Link(layout.CenterOf(connection.CellA), layout.CenterOf(connection.CellB), connection.Kind));
            }
            foreach (BakedIssue issue in bake.Data.issues) cache.Issues.Add((layout.CenterOf(issue.Cell), issue.message));
            foreach (WorldRect outline in map.Outlines.Values) cache.Outlines.Add(Rect.MinMaxRect(outline.XMin, outline.YMin, outline.XMax, outline.YMax));
            return cache;
        }

        private static Dictionary<SpaceId, List<Cell>> OwnedWalls(LocationMap map)
        {
            var rule = new SouthWallOwnership();
            var owned = new Dictionary<SpaceId, List<Cell>>();
            for (int index = 0; index < map.Bounds.Area; index++)
            {
                Cell cell = map.Bounds.CellAt(index);
                SpaceId owner = map.FloorAt(cell).IsValid ? SpaceId.None : rule.OwnerOf(map, cell);
                if (owner.IsValid)
                {
                    if (!owned.TryGetValue(owner, out List<Cell> cells)) owned[owner] = cells = new List<Cell>();
                    cells.Add(cell);
                }
            }
            return owned;
        }

        private static Area AreaOf(CellLayout layout, IEnumerable<Cell> cells, Color color, string label)
        {
            Rect[] rects = RectMerger.Merge(cells).Select(rect => layout.WorldRectOf(rect)).ToArray();
            Vector2 labelPosition = rects.Length == 0 ? Vector2.zero : rects.OrderByDescending(rect => rect.width * rect.height).First().center;
            return new Area(rects, color, labelPosition, label);
        }

        private static string LabelOf(LocationSpace space)
        {
            string type = space.Label.HasType ? space.Label.TypeId : "no type";
            return $"{space.Name}\n{type} · {space.Kind} · {space.Key}";
        }

        private static Color ColorOf(SpaceKey key)
        {
            float hue = Mathf.Repeat(key.Value * 0.61803398875f, 1f);
            return Color.HSVToRGB(hue, 0.65f, 1f);
        }
    }
}
