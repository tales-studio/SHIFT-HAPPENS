using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Shapes;
using UnityEngine;
using UnityEngine.Tilemaps;
using NVector2 = System.Numerics.Vector2;

namespace ShiftHappens.Locations.Unity
{
    public sealed class WallGeometry
    {
        private const float BucketSize = 8f;

        private readonly List<List<NVector2>> polygons = new List<List<NVector2>>();
        private readonly Dictionary<(int, int), List<int>> buckets = new Dictionary<(int, int), List<int>>();
        private readonly List<ArtTile> art = new List<ArtTile>();
        private readonly Dictionary<(int, int), List<int>> artBuckets = new Dictionary<(int, int), List<int>>();
        private readonly Dictionary<Texture2D, TexturePixels> pixels = new Dictionary<Texture2D, TexturePixels>();
        private readonly Func<Texture2D, TexturePixels> readPixels;
        private readonly float solidAlpha;

        public WallGeometry(
            IEnumerable<Tilemap> tilemaps,
            Func<Texture2D, TexturePixels> readPixels = null,
            float solidAlpha = 0.9f,
            IEnumerable<Tilemap> extraTilemaps = null,
            IEnumerable<TileBase> wallTiles = null)
        {
            this.readPixels = readPixels;
            this.solidAlpha = solidAlpha;
            var added = new HashSet<Tilemap>();
            foreach (Tilemap tilemap in tilemaps ?? Enumerable.Empty<Tilemap>())
            {
                if (tilemap != null && added.Add(tilemap)) AddTilemap(tilemap, null);
            }

            HashSet<TileBase> tileFilter = ToTileSet(wallTiles);
            if (tileFilter == null) return;

            foreach (Tilemap tilemap in extraTilemaps ?? Enumerable.Empty<Tilemap>())
            {
                if (tilemap != null && !added.Contains(tilemap)) AddTilemap(tilemap, tileFilter);
            }
        }

        public static HashSet<TileBase> ToTileSet(IEnumerable<TileBase> tiles)
        {
            if (tiles == null) return null;

            var set = new HashSet<TileBase>();
            foreach (TileBase tile in tiles)
            {
                if (tile != null) set.Add(tile);
            }
            return set.Count > 0 ? set : null;
        }

        private void AddTilemap(Tilemap tilemap, HashSet<TileBase> filter)
        {
            foreach (List<NVector2> polygon in PolygonsOf(tilemap, filter)) Add(polygon);
            AddArtOf(tilemap, filter);
        }

        public bool IsWall(float x, float y)
        {
            if (!buckets.TryGetValue(BucketOf(x, y), out List<int> nearby)) return false;

            var point = new NVector2(x, y);
            return nearby.Any(index => PolygonRaster.Contains(polygons[index], point));
        }

        public bool IsWallArt(float x, float y) =>
            artBuckets.TryGetValue(BucketOf(x, y), out List<int> nearby) && nearby.Any(index => IsSolid(art[index], x, y));

        private bool IsSolid(ArtTile tile, float x, float y)
        {
            if (!tile.Bounds.Contains(new Vector2(x, y))) return false;

            Vector3 local = tile.WorldToLocal.MultiplyPoint3x4(new Vector3(x, y, 0f));
            Rect rect = tile.Sprite.textureRect;
            float px = local.x * tile.Sprite.pixelsPerUnit + tile.Sprite.pivot.x;
            float py = local.y * tile.Sprite.pixelsPerUnit + tile.Sprite.pivot.y;
            if (px < 0f || py < 0f || px >= rect.width || py >= rect.height) return false;

            TexturePixels image = PixelsOf(tile.Sprite.texture);
            return image == null || image.AlphaAt(rect.x + px, rect.y + py, tile.Sprite.texture) >= solidAlpha;
        }

        private TexturePixels PixelsOf(Texture2D texture)
        {
            if (readPixels == null || texture == null) return null;
            if (!pixels.TryGetValue(texture, out TexturePixels image))
            {
                image = readPixels(texture);
                pixels[texture] = image;
            }
            return image;
        }

        private void AddArtOf(Tilemap tilemap, HashSet<TileBase> filter)
        {
            foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
            {
                if (filter != null && !filter.Contains(tilemap.GetTile(position))) continue;

                Sprite sprite = tilemap.GetSprite(position);
                if (sprite != null) AddArt(ArtTile.Create(tilemap, position, sprite));
            }
        }

        public static IEnumerable<List<NVector2>> PolygonsOf(Tilemap tilemap, HashSet<TileBase> filter = null)
        {
            var points = new List<Vector2>();
            foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
            {
                if (filter != null && !filter.Contains(tilemap.GetTile(position))) continue;

                Sprite sprite = tilemap.GetSprite(position);
                if (sprite != null)
                {
                    foreach (List<NVector2> polygon in PolygonsOfTile(tilemap, position, sprite, points, filter != null)) yield return polygon;
                }
            }
        }

        private static IEnumerable<List<NVector2>> PolygonsOfTile(Tilemap tilemap, Vector3Int position, Sprite sprite, List<Vector2> points, bool fallbackToCell)
        {
            int shapeCount = sprite.GetPhysicsShapeCount();
            if (shapeCount == 0 && fallbackToCell)
            {
                yield return CellPolygon(tilemap, position);
                yield break;
            }

            Vector3 anchor = tilemap.CellToLocalInterpolated(position + tilemap.tileAnchor);
            Matrix4x4 shape = tilemap.orientationMatrix * tilemap.GetTransformMatrix(position);
            for (int i = 0; i < shapeCount; i++)
            {
                sprite.GetPhysicsShape(i, points);
                yield return points
                    .Select(point => tilemap.transform.TransformPoint(anchor + shape.MultiplyPoint3x4(point)))
                    .Select(world => new NVector2(world.x, world.y))
                    .ToList();
            }
        }

        private static List<NVector2> CellPolygon(Tilemap tilemap, Vector3Int position)
        {
            return new List<NVector2>
            {
                CornerWorld(tilemap, position, 0f, 0f),
                CornerWorld(tilemap, position, 1f, 0f),
                CornerWorld(tilemap, position, 1f, 1f),
                CornerWorld(tilemap, position, 0f, 1f)
            };
        }

        private static NVector2 CornerWorld(Tilemap tilemap, Vector3Int position, float dx, float dy)
        {
            Vector3 world = tilemap.transform.TransformPoint(tilemap.CellToLocalInterpolated(position + new Vector3(dx, dy, 0f)));
            return new NVector2(world.x, world.y);
        }

        private void Add(List<NVector2> polygon)
        {
            if (polygon.Count < 3) return;

            int index = polygons.Count;
            polygons.Add(polygon);
            float minX = polygon.Min(p => p.X), maxX = polygon.Max(p => p.X);
            float minY = polygon.Min(p => p.Y), maxY = polygon.Max(p => p.Y);
            (int x0, int y0) = BucketOf(minX, minY);
            (int x1, int y1) = BucketOf(maxX, maxY);
            for (int by = y0; by <= y1; by++)
            {
                for (int bx = x0; bx <= x1; bx++) BucketAt(bx, by).Add(index);
            }
        }

        private void AddArt(ArtTile tile)
        {
            int index = art.Count;
            art.Add(tile);
            (int x0, int y0) = BucketOf(tile.Bounds.xMin, tile.Bounds.yMin);
            (int x1, int y1) = BucketOf(tile.Bounds.xMax, tile.Bounds.yMax);
            for (int by = y0; by <= y1; by++)
            {
                for (int bx = x0; bx <= x1; bx++) BucketIn(artBuckets, bx, by).Add(index);
            }
        }

        private static List<int> BucketIn(Dictionary<(int, int), List<int>> map, int x, int y)
        {
            if (!map.TryGetValue((x, y), out List<int> list))
            {
                list = new List<int>();
                map[(x, y)] = list;
            }
            return list;
        }

        private List<int> BucketAt(int x, int y)
        {
            if (!buckets.TryGetValue((x, y), out List<int> list))
            {
                list = new List<int>();
                buckets[(x, y)] = list;
            }
            return list;
        }

        private static (int, int) BucketOf(float x, float y) => ((int)Math.Floor(x / BucketSize), (int)Math.Floor(y / BucketSize));
    }
}
