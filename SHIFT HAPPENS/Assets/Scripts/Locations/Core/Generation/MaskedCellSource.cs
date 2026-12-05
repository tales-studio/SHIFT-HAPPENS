using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation
{
    public sealed class MaskedCellSource : ICellSource
    {
        private readonly ICellSource inner;
        private readonly CellRect[] excluded;

        public MaskedCellSource(ICellSource inner, IEnumerable<CellRect> excluded)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.excluded = (excluded ?? Enumerable.Empty<CellRect>()).ToArray();
        }

        public CellLayout Layout => inner.Layout;
        public CellRect Bounds => inner.Bounds;

        public bool IsWalkable(Cell cell) => inner.IsWalkable(cell) && !IsExcluded(cell);

        public bool IsVoid(Cell cell) => inner.IsVoid(cell);

        private bool IsExcluded(Cell cell) => excluded.Any(rect => rect.Contains(cell));
    }
}
