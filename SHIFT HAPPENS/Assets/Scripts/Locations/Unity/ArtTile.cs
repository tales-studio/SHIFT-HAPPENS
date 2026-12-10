using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShiftHappens.Locations.Unity
{
    public sealed class ArtTile
    {
        private ArtTile(Sprite sprite, Matrix4x4 localToWorld, Matrix4x4 worldToLocal, Rect bounds)
        {
            Sprite = sprite;
            LocalToWorld = localToWorld;
            WorldToLocal = worldToLocal;
            Bounds = bounds;
        }

        public Sprite Sprite { get; }
        public Matrix4x4 LocalToWorld { get; }
        public Matrix4x4 WorldToLocal { get; }
        public Rect Bounds { get; }

        public WorldRect TransformLocalXBand(float localMinX, float localMaxX)
        {
            Vector3 min = Sprite.bounds.min;
            Vector3 max = Sprite.bounds.max;
            return WorldRectOf(LocalToWorld, localMinX, min.y, localMaxX, max.y);
        }

        public WorldRect TransformLocalYBand(float localMinY, float localMaxY)
        {
            Vector3 min = Sprite.bounds.min;
            Vector3 max = Sprite.bounds.max;
            return WorldRectOf(LocalToWorld, min.x, localMinY, max.x, localMaxY);
        }

        public static ArtTile Create(Tilemap tilemap, Vector3Int position, Sprite sprite)
        {
            Vector3 anchor = tilemap.CellToLocalInterpolated(position + tilemap.tileAnchor);
            Matrix4x4 localToWorld = tilemap.transform.localToWorldMatrix * Matrix4x4.Translate(anchor) * tilemap.orientationMatrix * tilemap.GetTransformMatrix(position);
            WorldRect rect = WorldRectOf(localToWorld, sprite.bounds.min.x, sprite.bounds.min.y, sprite.bounds.max.x, sprite.bounds.max.y);
            return new ArtTile(sprite, localToWorld, localToWorld.inverse, Rect.MinMaxRect(rect.XMin, rect.YMin, rect.XMax, rect.YMax));
        }

        private static WorldRect WorldRectOf(Matrix4x4 localToWorld, float x0, float y0, float x1, float y1)
        {
            Vector3 a = localToWorld.MultiplyPoint3x4(new Vector3(x0, y0, 0f));
            Vector3 b = localToWorld.MultiplyPoint3x4(new Vector3(x1, y1, 0f));
            return new WorldRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
    }
}
