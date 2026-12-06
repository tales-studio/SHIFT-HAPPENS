using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Shapes
{
    public sealed class RoomOutlines
    {
        private const int Samples = 5;
        private const float CoreShare = 0.5f;
        private const float MinBorder = 0.2f;

        private readonly Func<float, float, bool> isWall;

        public RoomOutlines(Func<float, float, bool> isWall, Func<float, float, bool> isWallArt = null, float sideReach = 3f, float maxNorthWall = 16f, float step = 0.05f)
        {
            if (isWall == null) throw new ArgumentNullException(nameof(isWall));

            this.isWall = isWallArt ?? isWall;
            SideReach = sideReach;
            MaxNorthWall = maxNorthWall;
            Step = Math.Max(0.01f, step);
        }

        public float SideReach { get; }
        public float MaxNorthWall { get; }
        public float Step { get; }

        public Dictionary<SpaceId, WorldRect> Measure(ILocationQuery map)
        {
            Dictionary<SpaceId, List<Cell>> cellsByRoot = CellsByRoot(map);
            return map.Spaces
                .Where(space => space.Kind == SpaceKind.Closed && !space.HasParent)
                .ToDictionary(space => space.Id, space => MeasureCells(map.Layout, cellsByRoot[space.Id]));
        }

        public WorldRect Measure(ILocationQuery map, SpaceId room) =>
            MeasureCells(map.Layout, map.Spaces.Where(space => map.RootOf(space.Id) == room).SelectMany(space => space.Cells).ToList());

        private static Dictionary<SpaceId, List<Cell>> CellsByRoot(ILocationQuery map)
        {
            var cellsByRoot = new Dictionary<SpaceId, List<Cell>>();
            foreach (LocationSpace space in map.Spaces)
            {
                SpaceId root = map.RootOf(space.Id);
                if (!cellsByRoot.TryGetValue(root, out List<Cell> cells)) cellsByRoot[root] = cells = new List<Cell>();
                cells.AddRange(space.Cells);
            }
            return cellsByRoot;
        }

        private WorldRect MeasureCells(CellLayout layout, List<Cell> roomCells)
        {
            CellRect cells = CoreOf(roomCells);
            var interior = new WorldRect(layout.CornerX(cells.XMin), layout.CornerY(cells.YMin), layout.CornerX(cells.XMax + 1), layout.CornerY(cells.YMax + 1));

            var leftHits = SamplesAlong(interior.YMin, interior.YMax).Select(y => (y, x: Reach(interior.XMin, y, -1f, 0f))).ToList();
            var rightHits = SamplesAlong(interior.YMin, interior.YMax).Select(y => (y, x: Reach(interior.XMax, y, 1f, 0f))).ToList();

            float left = Closest(leftHits.Select(hit => hit.x), interior.XMin, Math.Max);
            float right = Closest(rightHits.Select(hit => hit.x), interior.XMax, Math.Min);
            float bottom = Closest(SamplesAlong(interior.XMin, interior.XMax).Select(x => Reach(x, interior.YMin, 0f, -1f)), interior.YMin, Math.Max);
            float border = BorderThickness(leftHits, rightHits);
            float top = Closest(SamplesAlong(interior.XMin, interior.XMax).Select(x => WallTop(x, interior.YMax)), interior.YMax + border, Math.Max) - border;
            return new WorldRect(left, bottom, right, Math.Max(top, interior.YMax));
        }

        public static CellRect CoreOf(List<Cell> cells)
        {
            if (cells.Count == 0) return CellRect.Empty;

            var rows = cells.GroupBy(cell => cell.Y).ToDictionary(group => group.Key, group => group.Count());
            var columns = cells.GroupBy(cell => cell.X).ToDictionary(group => group.Key, group => group.Count());
            int rowLimit = (int)Math.Ceiling(rows.Values.Max() * CoreShare);
            int columnLimit = (int)Math.Ceiling(columns.Values.Max() * CoreShare);
            var keptRows = rows.Where(pair => pair.Value >= rowLimit).Select(pair => pair.Key).ToList();
            var keptColumns = columns.Where(pair => pair.Value >= columnLimit).Select(pair => pair.Key).ToList();
            return new CellRect(keptColumns.Min(), keptRows.Min(), keptColumns.Max() - keptColumns.Min() + 1, keptRows.Max() - keptRows.Min() + 1);
        }

        private float? Reach(float x, float y, float dx, float dy)
        {
            if (isWall(x, y)) return Retreat(x, y, dx, dy);

            for (float distance = 0f; distance <= SideReach; distance += Step)
            {
                float px = x + dx * distance;
                float py = y + dy * distance;
                if (isWall(px, py)) return dx != 0f ? px - dx * Step * 0.5f : py - dy * Step * 0.5f;
            }
            return null;
        }

        private float? Retreat(float x, float y, float dx, float dy)
        {
            for (float distance = Step; distance <= SideReach; distance += Step)
            {
                float px = x - dx * distance;
                float py = y - dy * distance;
                if (!isWall(px, py)) return dx != 0f ? px + dx * Step * 0.5f : py + dy * Step * 0.5f;
            }
            return null;
        }

        private float? WallTop(float x, float y)
        {
            float? entry = Reach(x, y, 0f, 1f);
            if (entry == null) return null;

            float height = entry.Value;
            while (height - y <= MaxNorthWall && isWall(x, height + Step)) height += Step;
            return height + Step * 0.5f;
        }

        private float BorderThickness(List<(float y, float? x)> leftHits, List<(float y, float? x)> rightHits)
        {
            var thicknesses = leftHits.Where(hit => hit.x.HasValue).Select(hit => Through(hit.x.Value, hit.y, -1f))
                .Concat(rightHits.Where(hit => hit.x.HasValue).Select(hit => Through(hit.x.Value, hit.y, 1f)))
                .OrderBy(value => value)
                .ToArray();
            float[] real = thicknesses.Where(value => value >= MinBorder).ToArray();
            return real.Length == 0 ? 0f : real[0];
        }

        private float Through(float x, float y, float dx)
        {
            float distance = Step;
            while (distance <= SideReach && isWall(x + dx * distance, y)) distance += Step;
            return distance - Step * 0.5f;
        }

        private static IEnumerable<float> SamplesAlong(float from, float to)
        {
            for (int i = 1; i <= Samples; i++) yield return from + (to - from) * i / (Samples + 1);
        }

        private static float Closest(IEnumerable<float?> hits, float fallback, Func<float, float, float> pick)
        {
            float[] found = hits.Where(hit => hit.HasValue).Select(hit => hit.Value).ToArray();
            return found.Length == 0 ? fallback : found.Aggregate(pick);
        }
    }
}
