using System.Collections.Generic;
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
        Dictionary<RealityRegion, Dictionary<Vector3Int, Tile>> rooms = new Dictionary<RealityRegion, Dictionary<Vector3Int, Tile>>();
        HashSet<RealityRegion> roomsWithSquizo = new HashSet<RealityRegion>();

        foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
        {
            Tile tile = tilemap.GetTile<Tile>(cell);
            if (tile == null) continue;

            RealityRegion area = director.RegionAt(VisualCenter(tilemap, cell));
            if (area == null) continue;

            Tile squizo = SquizoTileFor(tile);
            if (squizo != null) roomsWithSquizo.Add(area);

            if (!rooms.ContainsKey(area)) rooms[area] = new Dictionary<Vector3Int, Tile>();
            rooms[area][cell] = squizo != null ? squizo : tile;
        }

        if (roomsWithSquizo.Count == 0) return;

        Tilemap overlay = CreateOverlay(tilemap);

        foreach (RealityRegion area in roomsWithSquizo)
        {
            TilemapRoomView view = new TilemapRoomView(tilemap, overlay, rooms[area]);
            views.Add(view);
            RealityViews.Register(view);
        }
    }

    private static Vector2 VisualCenter(Tilemap tilemap, Vector3Int cell)
    {
        Vector3 center = tilemap.GetCellCenterWorld(cell);
        Sprite sprite = tilemap.GetSprite(cell);
        return sprite != null ? (Vector2)(center + sprite.bounds.center) : (Vector2)center;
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
