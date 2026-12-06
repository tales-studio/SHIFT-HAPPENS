using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShiftHappens.Locations.Unity
{
    public sealed class ArtTile
    {
        private ArtTile(Sprite sprite, Matrix4x4 worldToLocal, Rect bounds)
        {
            Sprite = sprite;
            WorldToLocal = worldToLocal;
            Bounds = bounds;
        }

        public Sprite Sprite { get; }
        public Matrix4x4 WorldToLocal { get; }
        public Rect Bounds { get; }

        public static ArtTile Create(Tilemap tilemap, Vector3Int position, Sprite sprite)
        {
            Vector3 anchor = tilemap.CellToLocalInterpolated(position + tilemap.tileAnchor);
            Matrix4x4 localToWorld = tilemap.transform.localToWorldMatrix * Matrix4x4.Translate(anchor) * tilemap.orientationMatrix * tilemap.GetTransformMatrix(position);
            Vector3 a = localToWorld.MultiplyPoint3x4(sprite.bounds.min);
            Vector3 b = localToWorld.MultiplyPoint3x4(sprite.bounds.max);
            Rect bounds = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            return new ArtTile(sprite, localToWorld.inverse, bounds);
        }
    }
}
