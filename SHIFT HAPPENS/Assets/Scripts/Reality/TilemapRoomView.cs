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

    public TilemapRoomView(Tilemap original, Tilemap overlay, Dictionary<Vector3Int, Tile> squizoTiles)
    {
        this.original = original;
        this.overlay = overlay;

        cells = new Vector3Int[squizoTiles.Count];
        this.squizoTiles = new TileChangeData[squizoTiles.Count];
        noTiles = new TileBase[squizoTiles.Count];

        int index = 0;
        foreach (KeyValuePair<Vector3Int, Tile> cell in squizoTiles)
        {
            cells[index] = cell.Key;
            this.squizoTiles[index] = SquizoChange(cell.Key, cell.Value);
            original.RemoveTileFlags(cell.Key, TileFlags.LockColor);
            Position = original.GetCellCenterWorld(cell.Key);
            index++;
        }
    }

    public Vector2 Position { get; }

    public void SetLayer(RealityRegion source, RealityLayer newLayer)
    {
        if (newLayer == layer) return;

        layer = newLayer;
        bool squizo = layer == RealityLayer.Squizo;

        if (squizo) overlay.SetTiles(squizoTiles, true);
        else overlay.SetTiles(cells, noTiles);

        Color originalColor = squizo ? Color.clear : Color.white;
        foreach (Vector3Int cell in cells)
        {
            original.SetColor(cell, originalColor);
        }
    }

    private TileChangeData SquizoChange(Vector3Int cell, Tile tile)
    {
        Matrix4x4 transform = original.GetTransformMatrix(cell) * tile.transform;
        return new TileChangeData(cell, tile, Color.white, transform);
    }
}
