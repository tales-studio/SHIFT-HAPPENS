using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Shapes;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShiftHappens.Locations.Unity
{
    public sealed class TilemapColliderCellSource : ICellSource
    {
        private readonly bool[] walkable;
        private readonly bool[] empty;

        private TilemapColliderCellSource(CellLayout layout, CellRect bounds, bool[] walkable, bool[] empty)
        {
            this.empty = empty;
            Layout = layout;
            Bounds = bounds;
            this.walkable = walkable;
        }

        public CellLayout Layout { get; }
        public CellRect Bounds { get; }

        public bool IsWalkable(Cell cell) => Bounds.Contains(cell) && walkable[Bounds.IndexOf(cell)];

        public bool IsVoid(Cell cell) => !Bounds.Contains(cell) || empty[Bounds.IndexOf(cell)];

        public static TilemapColliderCellSource Build(
            Tilemap floor,
            IEnumerable<Tilemap> blockers,
            float cellSize,
            int marginTiles = 2,
            IEnumerable<Collider2D> obstacles = null,
            IEnumerable<Collider2D> blockingTriggers = null,
            IEnumerable<Rect> excludedWorldRects = null)
        {
            if (floor == null) throw new ArgumentNullException(nameof(floor));

            float tileSize = floor.layoutGrid.cellSize.x;
            BoundsInt tiles = floor.cellBounds;
            Vector3 min = floor.CellToWorld(tiles.min) - Vector3.one * (tileSize * marginTiles);
            Vector3 max = floor.CellToWorld(tiles.max) + Vector3.one * (tileSize * marginTiles);

            var layout = new CellLayout(min.x, min.y, cellSize);
            var bounds = new CellRect(0, 0, Mathf.CeilToInt((max.x - min.x) / cellSize), Mathf.CeilToInt((max.y - min.y) / cellSize));
            bool[] blocked = new bool[bounds.Area];
            foreach (Tilemap blocker in blockers ?? Enumerable.Empty<Tilemap>()) MarkTilemap(blocker, layout, bounds, blocked);
            foreach (Collider2D obstacle in obstacles ?? Enumerable.Empty<Collider2D>()) MarkCollider(obstacle, layout, bounds, blocked);
            foreach (Collider2D trigger in blockingTriggers ?? Enumerable.Empty<Collider2D>()) MarkShape(trigger, layout, bounds, blocked);
            foreach (Rect excluded in excludedWorldRects ?? Enumerable.Empty<Rect>()) MarkExcluded(excluded, layout, bounds, blocked);

            bool[] walkable = new bool[bounds.Area];
            bool[] empty = new bool[bounds.Area];
            for (int index = 0; index < bounds.Area; index++)
            {
                Vector2 center = layout.CenterOf(bounds.CellAt(index));
                empty[index] = !floor.HasTile(floor.WorldToCell(center));
                walkable[index] = !blocked[index] && !empty[index];
            }
            return new TilemapColliderCellSource(layout, bounds, walkable, empty);
        }

        public static List<Tilemap> FindBlockingTilemaps(Grid grid) =>
            grid.GetComponentsInChildren<Tilemap>(true)
                .Where(tilemap => tilemap.TryGetComponent(out TilemapCollider2D collider) && collider.enabled && !collider.isTrigger)
                .ToList();

        private static void MarkCollider(Collider2D collider, CellLayout layout, CellRect bounds, bool[] blocked)
        {
            if (collider == null || collider.isTrigger) return;

            MarkShape(collider, layout, bounds, blocked);
        }

        private static void MarkShape(Collider2D collider, CellLayout layout, CellRect bounds, bool[] blocked)
        {
            if (collider == null) return;

            foreach (List<Vector2> shape in ColliderShapes.WorldPolygons(collider))
            {
                PolygonRaster.Mark(shape.Select(point => new System.Numerics.Vector2(point.x, point.y)).ToList(), layout, bounds, blocked);
            }
        }

        private static void MarkTilemap(Tilemap tilemap, CellLayout layout, CellRect bounds, bool[] blocked)
        {
            foreach (List<System.Numerics.Vector2> polygon in WallGeometry.PolygonsOf(tilemap)) PolygonRaster.Mark(polygon, layout, bounds, blocked);
        }

        private static void MarkExcluded(Rect worldRect, CellLayout layout, CellRect bounds, bool[] blocked)
        {
            CellRect area = layout.CenteredIn(worldRect);
            int xMin = Math.Max(area.XMin, bounds.XMin);
            int xMax = Math.Min(area.XMax, bounds.XMax);
            int yMin = Math.Max(area.YMin, bounds.YMin);
            int yMax = Math.Min(area.YMax, bounds.YMax);

            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++) blocked[bounds.IndexOf(new Cell(x, y))] = true;
            }
        }
    }
}
