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

        public WallGeometry(IEnumerable<Tilemap> tilemaps, Func<Texture2D, TexturePixels> readPixels = null, float solidAlpha = 0.9f)
        {
            this.readPixels = readPixels;
            this.solidAlpha = solidAlpha;
            foreach (Tilemap tilemap in tilemaps ?? Enumerable.Empty<Tilemap>())
            {
                foreach (List<NVector2> polygon in PolygonsOf(tilemap)) Add(polygon);
                AddArtOf(tilemap);
            }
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

        private void AddArtOf(Tilemap tilemap)
        {
            foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
            {
                Sprite sprite = tilemap.GetSprite(position);
                if (sprite != null) AddArt(ArtTile.Create(tilemap, position, sprite));
            }
        }

        public static IEnumerable<List<NVector2>> PolygonsOf(Tilemap tilemap)
        {
            var points = new List<Vector2>();
            foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
            {
                Sprite sprite = tilemap.GetSprite(position);
                if (sprite != null)
                {
                    foreach (List<NVector2> polygon in PolygonsOfTile(tilemap, position, sprite, points)) yield return polygon;
                }
            }
        }

        private static IEnumerable<List<NVector2>> PolygonsOfTile(Tilemap tilemap, Vector3Int position, Sprite sprite, List<Vector2> points)
        {
            Vector3 anchor = tilemap.CellToLocalInterpolated(position + tilemap.tileAnchor);
            Matrix4x4 shape = tilemap.orientationMatrix * tilemap.GetTransformMatrix(position);
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                sprite.GetPhysicsShape(i, points);
                yield return points
                    .Select(point => tilemap.transform.TransformPoint(anchor + shape.MultiplyPoint3x4(point)))
                    .Select(world => new NVector2(world.x, world.y))
                    .ToList();
            }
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
