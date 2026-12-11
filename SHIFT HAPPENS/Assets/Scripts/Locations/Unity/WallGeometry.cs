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
        private const float BoundaryEpsilon = 0.001f;

        private readonly List<Ordered<List<NVector2>>> polygons = new List<Ordered<List<NVector2>>>();
        private readonly Dictionary<(int, int), List<int>> buckets = new Dictionary<(int, int), List<int>>();
        private readonly List<Ordered<ArtTile>> art = new List<Ordered<ArtTile>>();
        private readonly Dictionary<(int, int), List<int>> artBuckets = new Dictionary<(int, int), List<int>>();
        private readonly List<Ordered<ArtTile>> ignoredArt = new List<Ordered<ArtTile>>();
        private readonly Dictionary<(int, int), List<int>> ignoredBuckets = new Dictionary<(int, int), List<int>>();
        private readonly List<WallCover> wallCovers = new List<WallCover>();
        private readonly Dictionary<(int, int), List<int>> wallCoverBuckets = new Dictionary<(int, int), List<int>>();
        private readonly List<Ordered<WorldRect>> horizontalCaps = new List<Ordered<WorldRect>>();
        private readonly List<Ordered<WorldRect>> verticalCaps = new List<Ordered<WorldRect>>();
        private readonly Dictionary<Texture2D, TexturePixels> pixels = new Dictionary<Texture2D, TexturePixels>();
        private readonly Dictionary<Sprite, bool> thinCaps = new Dictionary<Sprite, bool>();
        private readonly Dictionary<Sprite, CapBody?> capBodies = new Dictionary<Sprite, CapBody?>();
        private readonly Dictionary<Sprite, CapBand?> capBars = new Dictionary<Sprite, CapBand?>();
        private readonly Dictionary<Sprite, CapBand?> verticalBars = new Dictionary<Sprite, CapBand?>();
        private readonly Func<Texture2D, TexturePixels> readPixels;
        private readonly float solidAlpha;

        public WallGeometry(
            IEnumerable<Tilemap> tilemaps,
            Func<Texture2D, TexturePixels> readPixels = null,
            float solidAlpha = 0.9f,
            IEnumerable<Tilemap> extraTilemaps = null,
            IEnumerable<TileBase> wallTiles = null,
            IEnumerable<TileBase> ignoredTiles = null,
            IEnumerable<SpriteRenderer> wallCoverSprites = null,
            bool ignoredOnly = false)
        {
            this.readPixels = readPixels;
            this.solidAlpha = solidAlpha;
            HashSet<TileBase> exclude = ToTileSet(ignoredTiles);
            var added = new HashSet<Tilemap>();
            TileOrder? minWallOrder = null;
            foreach (Tilemap tilemap in tilemaps ?? Enumerable.Empty<Tilemap>())
            {
                if (tilemap != null && added.Add(tilemap))
                {
                    TileOrder order = OrderOf(tilemap);
                    if (!minWallOrder.HasValue || order.CompareTo(minWallOrder.Value) < 0) minWallOrder = order;
                    AddTilemap(tilemap, null, exclude);
                }
            }

            HashSet<TileBase> tileFilter = ToTileSet(wallTiles);
            foreach (Tilemap tilemap in extraTilemaps ?? Enumerable.Empty<Tilemap>())
            {
                if (tilemap == null || added.Contains(tilemap)) continue;
                if (exclude != null) AddIgnoredOf(tilemap, exclude);
                if (ignoredOnly) continue;
                if (tileFilter != null) AddTilemap(tilemap, tileFilter, exclude);
                else AddArtOf(tilemap, null, exclude);
            }

            foreach (SpriteRenderer renderer in wallCoverSprites ?? Enumerable.Empty<SpriteRenderer>())
            {
                AddWallCover(renderer, minWallOrder);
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

        private void AddTilemap(Tilemap tilemap, HashSet<TileBase> filter, HashSet<TileBase> exclude)
        {
            TileOrder order = OrderOf(tilemap);
            foreach (List<NVector2> polygon in PolygonsOf(tilemap, filter, exclude)) Add(polygon, order);
            AddArtOf(tilemap, filter, exclude);
        }

        public bool IsWall(float x, float y)
        {
            if (!buckets.TryGetValue(BucketOf(x, y), out List<int> nearby)) return false;

            var point = new NVector2(x, y);
            return nearby.Any(index => PolygonRaster.Contains(polygons[index].Value, point) && !IsOccluded(x, y, polygons[index].Order));
        }

        public bool IsWallArt(float x, float y) =>
            artBuckets.TryGetValue(BucketOf(x, y), out List<int> nearby) &&
            nearby.Any(index => IsSolid(art[index].Value, x, y) && !IsOccluded(x, y, art[index].Order));

        public bool IsIgnored(float x, float y) =>
            ignoredBuckets.TryGetValue(BucketOf(x, y), out List<int> nearby) &&
            nearby.Any(index => IsSolid(ignoredArt[index].Value, x, y));

        public IReadOnlyList<WorldRect> HorizontalWallCaps() =>
            horizontalCaps
                .Where(cap => !IsOccludedRectCenter(cap))
                .Select(cap => cap.Value)
                .ToList();

        public IReadOnlyList<WorldRect> VerticalWallCaps() =>
            verticalCaps
                .Where(cap => !IsOccludedRectCenter(cap) && !TouchesAdjacentVerticalBorder(cap.Value))
                .Select(cap => cap.Value)
                .ToList();

        private bool IsOccludedRectCenter(Ordered<WorldRect> cap) =>
            IsOccluded((cap.Value.XMin + cap.Value.XMax) * 0.5f, (cap.Value.YMin + cap.Value.YMax) * 0.5f, cap.Order);

        private bool TouchesAdjacentVerticalBorder(WorldRect cap)
        {
            float yLow = cap.YMin + cap.Height * 0.25f;
            float yHigh = cap.YMin + cap.Height * 0.75f;
            return (IsBrightArt(cap.XMin - 0.15f, yLow) && IsBrightArt(cap.XMin - 0.15f, yHigh)) ||
                   (IsBrightArt(cap.XMax + 0.15f, yLow) && IsBrightArt(cap.XMax + 0.15f, yHigh));
        }

        private bool IsBrightArt(float x, float y)
        {
            if (!artBuckets.TryGetValue(BucketOf(x, y), out List<int> nearby)) return false;

            foreach (int index in nearby)
            {
                Ordered<ArtTile> entry = art[index];
                if (IsOccluded(x, y, entry.Order)) continue;
                if (!TrySampleTile(entry.Value, x, y, out TexturePixels image, out float tx, out float ty)) continue;
                if (image != null &&
                    image.AlphaAt(tx, ty, entry.Value.Sprite.texture) >= solidAlpha &&
                    image.BrightnessAt(tx, ty, entry.Value.Sprite.texture) >= 0.88f)
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsThinCap(float x, float y)
        {
            if (!artBuckets.TryGetValue(BucketOf(x, y), out List<int> nearby)) return false;

            bool anyThin = false;
            foreach (int index in nearby)
            {
                Ordered<ArtTile> entry = art[index];
                if (!IsSolid(entry.Value, x, y) || IsOccluded(x, y, entry.Order)) continue;
                if (!IsThinCapSprite(entry.Value.Sprite)) return false;
                anyThin = true;
            }
            return anyThin;
        }

        public bool IsWallCover(float x, float y)
        {
            if (!wallCoverBuckets.TryGetValue(BucketOf(x, y), out List<int> nearby)) return false;

            foreach (int index in nearby)
            {
                WallCover cover = wallCovers[index];
                if (IsCoverSolid(cover, x, y) && !HasSolidAbove(art, artBuckets, x, y, cover.Order, false) && !IsOccluded(x, y, cover.Order))
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsCoverSolid(WallCover cover, float x, float y)
        {
            if (!TrySampleSprite(cover.Sprite, cover.Bounds, cover.WorldToLocal, x, y, out TexturePixels image, out float tx, out float ty, cover.FlipX, cover.FlipY))
            {
                return false;
            }
            return image == null || image.AlphaAt(tx, ty, cover.Sprite.texture) >= solidAlpha;
        }

        private void AddWallCover(SpriteRenderer renderer, TileOrder? minWallOrder)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.sprite == null) return;

            TileOrder coverOrder = OrderOf(renderer);
            if (minWallOrder.HasValue && coverOrder.CompareTo(minWallOrder.Value) < 0) return;

            Bounds b = renderer.bounds;
            if (b.size.x <= 0f || b.size.y <= 0f) return;

            Rect bounds = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            int index = wallCovers.Count;
            wallCovers.Add(new WallCover(bounds, renderer.transform.worldToLocalMatrix, renderer.sprite, coverOrder, renderer.flipX, renderer.flipY));
            AddToBuckets(wallCoverBuckets, index, bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax);
        }

        private bool IsOccluded(float x, float y, TileOrder order) =>
            HasSolidAbove(ignoredArt, ignoredBuckets, x, y, order, interiorOnly: true);

        private bool HasSolidAbove(
            List<Ordered<ArtTile>> entries,
            Dictionary<(int, int), List<int>> map,
            float x,
            float y,
            TileOrder order,
            bool interiorOnly)
        {
            if (!map.TryGetValue(BucketOf(x, y), out List<int> nearby)) return false;

            foreach (int index in nearby)
            {
                Ordered<ArtTile> entry = entries[index];
                if (entry.Order.CompareTo(order) <= 0) continue;
                if (interiorOnly && !ContainsInterior(entry.Value.Bounds, x, y)) continue;
                if (IsSolid(entry.Value, x, y)) return true;
            }
            return false;
        }

        private bool IsThinCapSprite(Sprite sprite)
        {
            if (sprite == null) return false;
            if (thinCaps.TryGetValue(sprite, out bool cached)) return cached;

            Rect rect = sprite.textureRect;
            float ppu = sprite.pixelsPerUnit;
            bool thin = rect.height <= ppu * 1.5f || HasEmptyMidline(sprite, rect);
            thinCaps[sprite] = thin;
            return thin;
        }

        private bool HasEmptyMidline(Sprite sprite, Rect rect)
        {
            TexturePixels image = PixelsOf(sprite.texture);
            if (image == null) return false;

            float py = rect.y + rect.height * 0.5f;
            for (int step = 0; step <= 16; step++)
            {
                float px = rect.x + rect.width * step / 16f;
                if (image.AlphaAt(px, py, sprite.texture) >= solidAlpha) return false;
            }
            return true;
        }

        private bool IsSolid(ArtTile tile, float x, float y)
        {
            if (!TrySampleTile(tile, x, y, out TexturePixels image, out float tx, out float ty)) return false;
            if (image == null) return true;
            if (image.AlphaAt(tx, ty, tile.Sprite.texture) < solidAlpha) return false;
            if (TryGetCapBody(tile.Sprite, out CapBody cap))
            {
                float py = ty - tile.Sprite.textureRect.y;
                if (py > cap.MaxPy) return image.BrightnessAt(tx, ty, tile.Sprite.texture) >= cap.MinBrightness;
            }
            return true;
        }

        private bool TrySampleTile(ArtTile tile, float x, float y, out TexturePixels image, out float tx, out float ty) =>
            TrySampleSprite(tile.Sprite, tile.Bounds, tile.WorldToLocal, x, y, out image, out tx, out ty);

        private bool TrySampleSprite(
            Sprite sprite,
            Rect bounds,
            Matrix4x4 worldToLocal,
            float x,
            float y,
            out TexturePixels image,
            out float tx,
            out float ty,
            bool flipX = false,
            bool flipY = false)
        {
            image = null;
            tx = 0f;
            ty = 0f;
            if (!ContainsPoint(bounds, x, y)) return false;

            Vector3 local = worldToLocal.MultiplyPoint3x4(new Vector3(x, y, 0f));
            if (flipX) local.x = -local.x;
            if (flipY) local.y = -local.y;
            Rect rect = sprite.textureRect;
            Vector2 offset = sprite.textureRectOffset;
            float px = ClampBoundary(local.x * sprite.pixelsPerUnit + sprite.pivot.x - offset.x, rect.width);
            float py = ClampBoundary(local.y * sprite.pixelsPerUnit + sprite.pivot.y - offset.y, rect.height);
            if (px < 0f || py < 0f || px >= rect.width || py >= rect.height) return false;

            image = PixelsOf(sprite.texture);
            tx = rect.x + px;
            ty = rect.y + py;
            return true;
        }

        private bool TryGetCapBody(Sprite sprite, out CapBody cap)
        {
            if (sprite == null)
            {
                cap = default;
                return false;
            }

            if (capBodies.TryGetValue(sprite, out CapBody? cached))
            {
                cap = cached ?? default;
                return cached.HasValue;
            }

            CapBody? computed = ComputeCapBody(sprite);
            capBodies[sprite] = computed;
            cap = computed ?? default;
            return computed.HasValue;
        }

        private CapBody? ComputeCapBody(Sprite sprite)
        {
            TexturePixels image = PixelsOf(sprite.texture);
            if (image == null) return null;

            Rect rect = sprite.textureRect;
            float offsetY = sprite.textureRectOffset.y;
            float px = rect.x + rect.width * 0.5f;
            int topPy = -1;
            float maxBrightness = 0f;
            for (int py = 0; py < (int)rect.height; py++)
            {
                float ty = rect.y + py;
                if (image.AlphaAt(px, ty, sprite.texture) < solidAlpha) continue;
                topPy = py;
                float b = image.BrightnessAt(px, ty, sprite.texture);
                if (b > maxBrightness) maxBrightness = b;
            }
            if (topPy < 0 || topPy + offsetY >= sprite.rect.height * 0.4f || maxBrightness <= 0f) return null;

            float threshold = maxBrightness * 0.88f;
            int brightTop = -1;
            for (int py = 0; py <= topPy; py++)
            {
                if (image.AlphaAt(px, rect.y + py, sprite.texture) >= solidAlpha &&
                    image.BrightnessAt(px, rect.y + py, sprite.texture) >= threshold)
                {
                    brightTop = py;
                }
            }
            if (brightTop < 0 || topPy - brightTop < 5) return null;
            return new CapBody(brightTop + 2f, threshold);
        }

        private bool TryGetCapBar(Sprite sprite, Dictionary<Sprite, CapBand?> cache, Func<Sprite, CapBand?> compute, out CapBand bar)
        {
            if (sprite == null)
            {
                bar = default;
                return false;
            }
            if (cache.TryGetValue(sprite, out CapBand? cached))
            {
                bar = cached ?? default;
                return cached.HasValue;
            }

            CapBand? computed = compute(sprite);
            cache[sprite] = computed;
            bar = computed ?? default;
            return computed.HasValue;
        }

        private CapBand? ComputeCapBar(Sprite sprite)
        {
            TexturePixels image = PixelsOf(sprite.texture);
            if (image == null) return null;

            Rect rect = sprite.textureRect;
            float offsetY = sprite.textureRectOffset.y;
            int h = (int)rect.height;
            float fullH = sprite.rect.height;
            float ppu = sprite.pixelsPerUnit;
            float maxBrightness = MaxBrightnessOf(image, rect, sprite.texture);
            if (maxBrightness <= 0f) return null;

            float threshold = maxBrightness * 0.90f;
            int yMin = h;
            int yMax = -1;
            for (int py = 0; py < h; py++)
            {
                int span = 0;
                float ty = rect.y + py;
                for (int s = 1; s < 16; s++)
                {
                    float px = rect.x + rect.width * s / 16f;
                    if (image.AlphaAt(px, ty, sprite.texture) >= solidAlpha &&
                        image.BrightnessAt(px, ty, sprite.texture) >= threshold)
                    {
                        span++;
                    }
                }
                if (span >= 12)
                {
                    if (py < yMin) yMin = py;
                    if (py > yMax) yMax = py;
                }
            }
            if (yMax < yMin || yMax - yMin + 1 > ppu * 1.25f) return null;
            if (yMin + offsetY > 8f && yMax + offsetY < fullH - 8f) return null;

            float originY = (sprite.pivot.y - offsetY) / ppu;
            return new CapBand(yMin / ppu - originY, (yMax + 1) / ppu - originY);
        }

        private CapBand? ComputeVerticalBar(Sprite sprite)
        {
            TexturePixels image = PixelsOf(sprite.texture);
            if (image == null) return null;

            Rect rect = sprite.textureRect;
            float offsetX = sprite.textureRectOffset.x;
            int w = (int)rect.width;
            float fullW = sprite.rect.width;
            float ppu = sprite.pixelsPerUnit;
            if (fullW < ppu * 4f) return null;

            if (w > ppu * 1.5f)
            {
                float midX = rect.x + rect.width * 0.5f;
                for (int s = 1; s < 16; s++)
                {
                    float ty = rect.y + rect.height * s / 16f;
                    if (image.AlphaAt(midX, ty, sprite.texture) >= solidAlpha) return null;
                }
            }

            if (MaxBrightnessOf(image, rect, sprite.texture) < 0.55f) return null;

            int xMin = w;
            int xMax = -1;
            for (int px = 0; px < w; px++)
            {
                int span = 0;
                float tx = rect.x + px;
                for (int s = 1; s < 16; s++)
                {
                    float ty = rect.y + rect.height * s / 16f;
                    if (image.AlphaAt(tx, ty, sprite.texture) >= solidAlpha) span++;
                }
                if (span >= 12)
                {
                    if (px < xMin) xMin = px;
                    if (px > xMax) xMax = px;
                }
            }
            if (xMax < xMin || xMax - xMin + 1 > ppu * 1.25f) return null;
            if (xMin + offsetX > 8f && xMax + offsetX < fullW - 8f) return null;

            float originX = (sprite.pivot.x - offsetX) / ppu;
            return new CapBand(xMin / ppu - originX, (xMax + 1) / ppu - originX);
        }

        private float MaxBrightnessOf(TexturePixels image, Rect rect, Texture2D texture)
        {
            float maxBrightness = 0f;
            for (int sy = 0; sy <= 16; sy++)
            {
                float ty = rect.y + Math.Min(rect.height - 1f, rect.height * sy / 16f);
                for (int sx = 1; sx < 16; sx++)
                {
                    float px = rect.x + rect.width * sx / 16f;
                    if (image.AlphaAt(px, ty, texture) < solidAlpha) continue;
                    float b = image.BrightnessAt(px, ty, texture);
                    if (b > maxBrightness) maxBrightness = b;
                }
            }
            return maxBrightness;
        }

        private readonly struct CapBand
        {
            public readonly float LocalMin;
            public readonly float LocalMax;

            public CapBand(float localMin, float localMax)
            {
                LocalMin = localMin;
                LocalMax = localMax;
            }
        }

        private readonly struct CapBody
        {
            public readonly float MaxPy;
            public readonly float MinBrightness;

            public CapBody(float maxPy, float minBrightness)
            {
                MaxPy = maxPy;
                MinBrightness = minBrightness;
            }
        }

        private static bool ContainsPoint(Rect bounds, float x, float y) =>
            x >= bounds.xMin - BoundaryEpsilon && x <= bounds.xMax + BoundaryEpsilon &&
            y >= bounds.yMin - BoundaryEpsilon && y <= bounds.yMax + BoundaryEpsilon;

        private static bool ContainsInterior(Rect bounds, float x, float y) =>
            x > bounds.xMin + BoundaryEpsilon && x < bounds.xMax - BoundaryEpsilon &&
            y > bounds.yMin + BoundaryEpsilon && y < bounds.yMax - BoundaryEpsilon;

        private static float ClampBoundary(float value, float limit)
        {
            if (value < 0f && value >= -0.05f) return 0f;
            if (value >= limit && value <= limit + 0.05f) return limit - 0.001f;
            return value;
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

        private void AddArtOf(Tilemap tilemap, HashSet<TileBase> filter, HashSet<TileBase> exclude)
        {
            BoundsInt bounds = tilemap.cellBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0 || bounds.size.z <= 0) return;

            TileBase[] block = tilemap.GetTilesBlock(bounds);
            TileOrder order = OrderOf(tilemap);
            int sizeX = bounds.size.x;
            int sizeY = bounds.size.y;
            int sizeZ = bounds.size.z;
            int idx = 0;

            for (int z = 0; z < sizeZ; z++)
            {
                int cellZ = bounds.zMin + z;
                for (int y = 0; y < sizeY; y++)
                {
                    int cellY = bounds.yMin + y;
                    for (int x = 0; x < sizeX; x++, idx++)
                    {
                        TileBase tile = block[idx];
                        if (tile == null || !MatchesFilter(tile, filter, exclude)) continue;

                        Vector3Int position = new Vector3Int(bounds.xMin + x, cellY, cellZ);
                        Sprite sprite = tilemap.GetSprite(position);
                        if (sprite == null) continue;

                        ArtTile artTile = ArtTile.Create(tilemap, position, sprite);
                        AddArt(new Ordered<ArtTile>(artTile, order), art, artBuckets);
                        if (TryGetCapBar(sprite, capBars, ComputeCapBar, out CapBand bar)) horizontalCaps.Add(new Ordered<WorldRect>(artTile.TransformLocalYBand(bar.LocalMin, bar.LocalMax), order));
                        if (TryGetCapBar(sprite, verticalBars, ComputeVerticalBar, out CapBand vbar)) verticalCaps.Add(new Ordered<WorldRect>(artTile.TransformLocalXBand(vbar.LocalMin, vbar.LocalMax), order));
                    }
                }
            }
        }

        private void AddIgnoredOf(Tilemap tilemap, HashSet<TileBase> include)
        {
            BoundsInt bounds = tilemap.cellBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0 || bounds.size.z <= 0) return;

            TileBase[] block = tilemap.GetTilesBlock(bounds);
            TileOrder order = OrderOf(tilemap);
            int sizeX = bounds.size.x;
            int sizeY = bounds.size.y;
            int sizeZ = bounds.size.z;
            int idx = 0;

            for (int z = 0; z < sizeZ; z++)
            {
                int cellZ = bounds.zMin + z;
                for (int y = 0; y < sizeY; y++)
                {
                    int cellY = bounds.yMin + y;
                    for (int x = 0; x < sizeX; x++, idx++)
                    {
                        TileBase tile = block[idx];
                        if (tile == null || !include.Contains(tile)) continue;

                        Vector3Int position = new Vector3Int(bounds.xMin + x, cellY, cellZ);
                        Sprite sprite = tilemap.GetSprite(position);
                        if (sprite != null) AddArt(new Ordered<ArtTile>(ArtTile.Create(tilemap, position, sprite), order), ignoredArt, ignoredBuckets);
                    }
                }
            }
        }

        public static bool RendersOnOrAbove(Tilemap candidate, Tilemap floor)
        {
            if (candidate == null || !candidate.TryGetComponent(out TilemapRenderer renderer) || !renderer.enabled) return false;
            if (floor == null || !floor.TryGetComponent(out TilemapRenderer floorRenderer)) return true;

            return OrderOf(renderer).CompareTo(OrderOf(floorRenderer)) >= 0;
        }

        private static TileOrder OrderOf(Tilemap tilemap) =>
            tilemap != null && tilemap.TryGetComponent(out TilemapRenderer renderer) ? OrderOf(renderer) : default;

        private static TileOrder OrderOf(Renderer renderer) =>
            new TileOrder(SortingLayer.GetLayerValueFromID(renderer.sortingLayerID), renderer.sortingOrder);

        public static IEnumerable<List<NVector2>> PolygonsOf(Tilemap tilemap, HashSet<TileBase> filter = null, HashSet<TileBase> exclude = null)
        {
            BoundsInt bounds = tilemap.cellBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0 || bounds.size.z <= 0) yield break;

            TileBase[] block = tilemap.GetTilesBlock(bounds);
            var points = new List<Vector2>();
            int sizeX = bounds.size.x;
            int sizeY = bounds.size.y;
            int sizeZ = bounds.size.z;
            int idx = 0;

            for (int z = 0; z < sizeZ; z++)
            {
                int cellZ = bounds.zMin + z;
                for (int y = 0; y < sizeY; y++)
                {
                    int cellY = bounds.yMin + y;
                    for (int x = 0; x < sizeX; x++, idx++)
                    {
                        TileBase tile = block[idx];
                        if (tile == null || !MatchesFilter(tile, filter, exclude)) continue;

                        Vector3Int position = new Vector3Int(bounds.xMin + x, cellY, cellZ);
                        Sprite sprite = tilemap.GetSprite(position);
                        if (sprite != null)
                        {
                            foreach (List<NVector2> polygon in PolygonsOfTile(tilemap, position, sprite, points, filter != null)) yield return polygon;
                        }
                    }
                }
            }
        }

        private static bool MatchesFilter(TileBase tile, HashSet<TileBase> include, HashSet<TileBase> exclude) =>
            (include == null || include.Contains(tile)) && (exclude == null || tile == null || !exclude.Contains(tile));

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

        private void Add(List<NVector2> polygon, TileOrder order)
        {
            if (polygon.Count < 3) return;

            int index = polygons.Count;
            polygons.Add(new Ordered<List<NVector2>>(polygon, order));
            AddToBuckets(
                buckets,
                index,
                polygon.Min(p => p.X),
                polygon.Min(p => p.Y),
                polygon.Max(p => p.X),
                polygon.Max(p => p.Y));
        }

        private static void AddArt(Ordered<ArtTile> entry, List<Ordered<ArtTile>> target, Dictionary<(int, int), List<int>> targetBuckets)
        {
            int index = target.Count;
            target.Add(entry);
            Rect bounds = entry.Value.Bounds;
            AddToBuckets(targetBuckets, index, bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax);
        }

        private static void AddToBuckets(Dictionary<(int, int), List<int>> targetBuckets, int index, float minX, float minY, float maxX, float maxY)
        {
            (int x0, int y0) = BucketOf(minX, minY);
            (int x1, int y1) = BucketOf(maxX, maxY);
            for (int by = y0; by <= y1; by++)
            {
                for (int bx = x0; bx <= x1; bx++) BucketIn(targetBuckets, bx, by).Add(index);
            }
        }

        private readonly struct TileOrder : IComparable<TileOrder>
        {
            public readonly int Layer;
            public readonly int Order;

            public TileOrder(int layer, int order)
            {
                Layer = layer;
                Order = order;
            }

            public int CompareTo(TileOrder other)
            {
                int layerComparison = Layer.CompareTo(other.Layer);
                return layerComparison != 0 ? layerComparison : Order.CompareTo(other.Order);
            }
        }

        private readonly struct Ordered<T>
        {
            public readonly T Value;
            public readonly TileOrder Order;

            public Ordered(T value, TileOrder order)
            {
                Value = value;
                Order = order;
            }
        }

        private readonly struct WallCover
        {
            public readonly Rect Bounds;
            public readonly Matrix4x4 WorldToLocal;
            public readonly Sprite Sprite;
            public readonly TileOrder Order;
            public readonly bool FlipX;
            public readonly bool FlipY;

            public WallCover(Rect bounds, Matrix4x4 worldToLocal, Sprite sprite, TileOrder order, bool flipX, bool flipY)
            {
                Bounds = bounds;
                WorldToLocal = worldToLocal;
                Sprite = sprite;
                Order = order;
                FlipX = flipX;
                FlipY = flipY;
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

        private static (int, int) BucketOf(float x, float y) => ((int)Math.Floor(x / BucketSize), (int)Math.Floor(y / BucketSize));
    }
}
