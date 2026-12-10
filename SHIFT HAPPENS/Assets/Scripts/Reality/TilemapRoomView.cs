using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TilemapRoomView : IRealityView
{
    private readonly Tilemap original;
    private readonly Tilemap overlay;
    private readonly Vector3Int[] cells;
    private readonly TileChangeData[] squizoTiles;
    private readonly TileBase[] noTiles;

    private RealityLayer layer;

    public TilemapRoomView(Tilemap original, Tilemap overlay, Dictionary<Vector3Int, Tile> squizoTiles, RealityRegion region)
    {
        this.original = original;
        this.overlay = overlay;
        Region = region;
        Position = region != null && region.Shapes.Count > 0 ? region.Shapes[0].center : Vector2.zero;

        cells = new Vector3Int[squizoTiles.Count];
        this.squizoTiles = new TileChangeData[squizoTiles.Count];
        noTiles = new TileBase[squizoTiles.Count];

        int index = 0;
        foreach (KeyValuePair<Vector3Int, Tile> cell in squizoTiles)
        {
            cells[index] = cell.Key;
            this.squizoTiles[index] = SquizoChange(cell.Key, cell.Value);
            original.RemoveTileFlags(cell.Key, TileFlags.LockColor);
            index++;
        }
    }

    public RealityRegion Region { get; }

    public Vector2 Position { get; }

    public void SetLayer(RealityRegion source, RealityLayer newLayer)
    {
        if (newLayer == layer) return;

        layer = newLayer;
        bool squizo = layer == RealityLayer.Squizo;

        if (squizo) overlay.SetTiles(squizoTiles, true);
        else overlay.SetTiles(cells, noTiles);

        Color originalColor = squizo ? Color.clear : Color.white;
        for (int i = 0; i < cells.Length; i++)
        {
            original.SetColor(cells[i], originalColor);
        }
    }

    private TileChangeData SquizoChange(Vector3Int cell, Tile tile)
    {
        Matrix4x4 transform = original.GetTransformMatrix(cell) * tile.transform;
        return new TileChangeData(cell, tile, Color.white, transform);
    }
}
