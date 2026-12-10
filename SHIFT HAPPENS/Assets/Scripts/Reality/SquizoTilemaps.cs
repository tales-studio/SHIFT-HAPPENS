using System.Collections.Generic;
using ShiftHappens.Locations.Unity;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class SquizoTilemaps : MonoBehaviour
{
    [SerializeField] private SquizoPalette palette;

    private readonly Dictionary<Tile, Tile> squizoTiles = new Dictionary<Tile, Tile>();
    private readonly List<TilemapRoomView> views = new List<TilemapRoomView>();

    private RealityDirector director;

    private void Start()
    {
        director = GetComponent<RealityDirector>();
        if (director == null)
        {
            Debug.LogWarning("SquizoTilemaps: no RealityDirector on this object, tiles will not change.", this);
            return;
        }

        foreach (Tilemap tilemap in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            AddViews(tilemap);
        }
    }

    private void OnDestroy()
    {
        foreach (TilemapRoomView view in views)
        {
            RealityViews.Unregister(view);
        }
    }

    private void AddViews(Tilemap tilemap)
    {
        BoundsInt bounds = tilemap.cellBounds;
        if (bounds.size.x <= 0 || bounds.size.y <= 0 || bounds.size.z <= 0) return;

        TileBase[] block = tilemap.GetTilesBlock(bounds);
        bool anySquizo = false;
        for (int i = 0; i < block.Length; i++)
        {
            if (block[i] is Tile candidate && SquizoTileFor(candidate) != null)
            {
                anySquizo = true;
                break;
            }
        }
        if (!anySquizo) return;

        Dictionary<RealityRegion, Dictionary<Vector3Int, Tile>> rooms = new Dictionary<RealityRegion, Dictionary<Vector3Int, Tile>>();
        HashSet<RealityRegion> roomsWithSquizo = new HashSet<RealityRegion>();

        bool isFloor = IsFloorTilemap(tilemap);
        Matrix4x4 tilemapToWorld = tilemap.transform.localToWorldMatrix;
        Matrix4x4 orientation = tilemap.orientationMatrix;
        bool identityOrientation = orientation == Matrix4x4.identity;
        Vector3 tileAnchor = tilemap.tileAnchor;

        int sizeX = bounds.size.x;
        int sizeY = bounds.size.y;
        int sizeZ = bounds.size.z;
        int minX = bounds.xMin;
        int minY = bounds.yMin;
        int minZ = bounds.zMin;

        int index = 0;
        for (int z = 0; z < sizeZ; z++)
        {
            for (int y = 0; y < sizeY; y++)
            {
                for (int x = 0; x < sizeX; x++, index++)
                {
                    Tile tile = block[index] as Tile;
                    if (tile == null) continue;

                    Vector3Int cell = new Vector3Int(minX + x, minY + y, minZ + z);
                    RealityRegion area = director.RegionAt(TileBounds(tilemap, cell, tile, tilemapToWorld, orientation, identityOrientation, tileAnchor), isFloor);
                    if (area == null) continue;

                    Tile squizo = SquizoTileFor(tile);
                    if (squizo != null) roomsWithSquizo.Add(area);

                    if (!rooms.TryGetValue(area, out Dictionary<Vector3Int, Tile> roomCells))
                    {
                        roomCells = new Dictionary<Vector3Int, Tile>();
                        rooms[area] = roomCells;
                    }
                    roomCells[cell] = squizo != null ? squizo : tile;
                }
            }
        }

        if (roomsWithSquizo.Count == 0) return;

        Tilemap overlay = CreateOverlay(tilemap);

        foreach (RealityRegion area in roomsWithSquizo)
        {
            TilemapRoomView view = new TilemapRoomView(tilemap, overlay, rooms[area], area);
            views.Add(view);
            RealityViews.Register(view);
        }
    }

    private static bool IsFloorTilemap(Tilemap tilemap) =>
        LocationSetup.Active != null ? tilemap == LocationSetup.Active.FloorTilemap : tilemap.name == "Floor";

    private static Rect TileBounds(
        Tilemap tilemap,
        Vector3Int cell,
        Tile tile,
        Matrix4x4 tilemapToWorld,
        Matrix4x4 orientation,
        bool identityOrientation,
        Vector3 tileAnchor)
    {
        Sprite sprite = tile.sprite != null ? tile.sprite : tilemap.GetSprite(cell);
        if (sprite == null) return new Rect((Vector2)tilemap.GetCellCenterWorld(cell), Vector2.zero);

        Vector3 anchor = tilemap.CellToLocalInterpolated(cell + tileAnchor);
        Matrix4x4 cellTransform = tilemap.GetTransformMatrix(cell);
        Bounds spriteBounds = sprite.bounds;

        Vector3 a;
        Vector3 b;
        if (identityOrientation && cellTransform == Matrix4x4.identity)
        {
            a = tilemapToWorld.MultiplyPoint3x4(anchor + spriteBounds.min);
            b = tilemapToWorld.MultiplyPoint3x4(anchor + spriteBounds.max);
        }
        else
        {
            Matrix4x4 localToWorld = tilemapToWorld * Matrix4x4.Translate(anchor) * orientation * cellTransform;
            a = localToWorld.MultiplyPoint3x4(spriteBounds.min);
            b = localToWorld.MultiplyPoint3x4(spriteBounds.max);
        }

        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    private Tile SquizoTileFor(Tile tile)
    {
        if (tile == null) return null;
        if (squizoTiles.TryGetValue(tile, out Tile cached)) return cached;

        Sprite squizoSprite = palette != null ? palette.SquizoOf(tile.sprite) : null;
        Tile squizo = squizoSprite != null ? ScriptableObject.CreateInstance<Tile>() : null;
        if (squizo != null)
        {
            squizo.sprite = squizoSprite;
            squizo.transform = Matrix4x4.Translate(PivotOffset(tile.sprite, squizoSprite));
        }

        squizoTiles[tile] = squizo;
        return squizo;
    }

    private static Vector2 PivotOffset(Sprite normal, Sprite squizo)
    {
        return squizo.pivot / squizo.pixelsPerUnit - normal.pivot / normal.pixelsPerUnit;
    }

    private static Tilemap CreateOverlay(Tilemap original)
    {
        GameObject overlayObject = new GameObject($"{original.name} (Squizo)");
        overlayObject.transform.SetParent(original.transform.parent, false);
        overlayObject.transform.localPosition = original.transform.localPosition;

        Tilemap overlay = overlayObject.AddComponent<Tilemap>();
        overlay.tileAnchor = original.tileAnchor;

        TilemapRenderer source = original.GetComponent<TilemapRenderer>();
        TilemapRenderer renderer = overlayObject.AddComponent<TilemapRenderer>();
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder;
        renderer.mode = source.mode;
        renderer.sharedMaterial = source.sharedMaterial;

        return overlay;
    }
}
