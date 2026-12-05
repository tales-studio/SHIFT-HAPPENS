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

        public static TilemapColliderCellSource Build(Tilemap floor, IEnumerable<Tilemap> blockers, float cellSize, int marginTiles = 2, IEnumerable<Collider2D> obstacles = null)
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

            foreach (List<Vector2> shape in ColliderShapes.WorldPolygons(collider))
            {
                PolygonRaster.Mark(shape.Select(point => new System.Numerics.Vector2(point.x, point.y)).ToList(), layout, bounds, blocked);
            }
        }

        private static void MarkTilemap(Tilemap tilemap, CellLayout layout, CellRect bounds, bool[] blocked)
        {
            var points = new List<Vector2>();
            var polygon = new List<System.Numerics.Vector2>();
            foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
            {
                Sprite sprite = tilemap.GetSprite(position);
                if (sprite != null) MarkTile(tilemap, position, sprite, points, polygon, layout, bounds, blocked);
            }
        }

        private static void MarkTile(Tilemap tilemap, Vector3Int position, Sprite sprite, List<Vector2> points,
            List<System.Numerics.Vector2> polygon, CellLayout layout, CellRect bounds, bool[] blocked)
        {
            Vector3 anchor = tilemap.CellToLocalInterpolated(position + tilemap.tileAnchor);
            Matrix4x4 shape = tilemap.orientationMatrix * tilemap.GetTransformMatrix(position);
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                sprite.GetPhysicsShape(i, points);
                polygon.Clear();
                foreach (Vector2 point in points)
                {
                    Vector3 world = tilemap.transform.TransformPoint(anchor + shape.MultiplyPoint3x4(point));
                    polygon.Add(new System.Numerics.Vector2(world.x, world.y));
                }
                PolygonRaster.Mark(polygon, layout, bounds, blocked);
            }
        }
    }
}
