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
            IEnumerable<TileBase> ignoredFloorTiles = null,
            IEnumerable<TileBase> wallTiles = null)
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
            MarkWallTiles(floor.layoutGrid, blockers, wallTiles, layout, bounds, blocked);
            foreach (Collider2D obstacle in obstacles ?? Enumerable.Empty<Collider2D>()) MarkCollider(obstacle, layout, bounds, blocked);
            foreach (Collider2D trigger in blockingTriggers ?? Enumerable.Empty<Collider2D>()) MarkShape(trigger, layout, bounds, blocked);

            HashSet<TileBase> ignored = WallGeometry.ToTileSet(ignoredFloorTiles);
            WallGeometry ignoredOverlays = BuildIgnoredOverlays(floor, ignoredFloorTiles, ignored);
            bool[] walkable = new bool[bounds.Area];
            bool[] empty = new bool[bounds.Area];
            for (int index = 0; index < bounds.Area; index++)
            {
                Vector2 center = layout.CenterOf(bounds.CellAt(index));
                TileBase tile = floor.GetTile(floor.WorldToCell(center));
                empty[index] = tile == null;
                walkable[index] = !blocked[index] && tile != null &&
                    (ignored == null || (!ignored.Contains(tile) && !ignoredOverlays.IsIgnored(center.x, center.y)));
            }
            return new TilemapColliderCellSource(layout, bounds, walkable, empty);
        }

        private static WallGeometry BuildIgnoredOverlays(Tilemap floor, IEnumerable<TileBase> ignoredFloorTiles, HashSet<TileBase> ignored)
        {
            if (ignored == null || floor.layoutGrid == null) return null;

            IEnumerable<Tilemap> overlays = floor.layoutGrid
                .GetComponentsInChildren<Tilemap>(false)
                .Where(candidate => candidate != floor && WallGeometry.RendersOnOrAbove(candidate, floor));
            return new WallGeometry(Enumerable.Empty<Tilemap>(), extraTilemaps: overlays, ignoredTiles: ignoredFloorTiles);
        }

        private static void MarkWallTiles(
            Grid grid,
            IEnumerable<Tilemap> blockers,
            IEnumerable<TileBase> wallTiles,
            CellLayout layout,
            CellRect bounds,
            bool[] blocked)
        {
            HashSet<TileBase> filter = WallGeometry.ToTileSet(wallTiles);
            if (grid == null || filter == null) return;

            var skipped = blockers != null ? new HashSet<Tilemap>(blockers) : new HashSet<Tilemap>();
            foreach (Tilemap tilemap in grid.GetComponentsInChildren<Tilemap>(true))
            {
                if (!skipped.Contains(tilemap)) MarkTilemap(tilemap, layout, bounds, blocked, filter);
            }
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

        private static void MarkTilemap(Tilemap tilemap, CellLayout layout, CellRect bounds, bool[] blocked, HashSet<TileBase> filter = null)
        {
            foreach (List<System.Numerics.Vector2> polygon in WallGeometry.PolygonsOf(tilemap, filter)) PolygonRaster.Mark(polygon, layout, bounds, blocked);
        }
    }
}
