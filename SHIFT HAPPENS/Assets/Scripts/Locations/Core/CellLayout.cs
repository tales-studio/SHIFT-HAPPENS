using System;
using UnityEngine;

namespace ShiftHappens.Locations
{
    public readonly struct CellLayout
    {
        public readonly float OriginX;
        public readonly float OriginY;
        public readonly float CellSize;

        public CellLayout(float originX, float originY, float cellSize)
        {
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize));

            OriginX = originX;
            OriginY = originY;
            CellSize = cellSize;
        }

        public Cell CellAt(float x, float y) =>
            new Cell((int)Math.Floor((x - OriginX) / CellSize), (int)Math.Floor((y - OriginY) / CellSize));

        public Cell CellAt(Vector2 worldPosition) => CellAt(worldPosition.x, worldPosition.y);

        public Cell CellAt(Vector3 worldPosition) => CellAt(worldPosition.x, worldPosition.y);

        public float CenterX(Cell cell) => OriginX + (cell.X + 0.5f) * CellSize;
        public float CenterY(Cell cell) => OriginY + (cell.Y + 0.5f) * CellSize;

        public float CornerX(int x) => OriginX + x * CellSize;
        public float CornerY(int y) => OriginY + y * CellSize;
    }
}