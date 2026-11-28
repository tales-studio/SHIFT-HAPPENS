using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TilemapRoomView : IRealityView
{
    private readonly Tilemap original;
    private readonly Tilemap overlay;
    private readonly Dictionary<Vector3Int, Tile> squizoTiles;

    private RealityLayer layer;

    public TilemapRoomView(Tilemap original, Tilemap overlay, Dictionary<Vector3Int, Tile> squizoTiles)
    {
        this.original = original;
        this.overlay = overlay;
        this.squizoTiles = squizoTiles;

        foreach (Vector3Int cell in squizoTiles.Keys)
        {
            original.RemoveTileFlags(cell, TileFlags.LockColor);
            Position = original.GetCellCenterWorld(cell);
        }
    }

    public Vector2 Position { get; }

    public void SetLayer(RealityLayer newLayer)
    {
        if (newLayer == layer) return;

        layer = newLayer;
        bool squizo = layer == RealityLayer.Squizo;

        foreach (KeyValuePair<Vector3Int, Tile> cell in squizoTiles)
        {
            overlay.SetTile(cell.Key, squizo ? cell.Value : null);
            overlay.SetTransformMatrix(cell.Key, original.GetTransformMatrix(cell.Key) * cell.Value.transform);
            original.SetColor(cell.Key, squizo ? Color.clear : Color.white);
        }
    }
}
