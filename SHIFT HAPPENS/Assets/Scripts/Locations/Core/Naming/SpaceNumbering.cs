using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Naming
{
    public static class SpaceNumbering
    {
        public static SpaceLabel[] Label(RoomTypeInfo type, IReadOnlyList<CellRect> rooms)
        {
            var labels = new SpaceLabel[rooms.Count];
            if (rooms.Count == 1) labels[0] = SpaceLabel.Plain(type.Id);
            else if (rooms.Count == 2 && type.HasPairNames) LabelPair(type, rooms, labels);
            else LabelNumbered(type, rooms, labels);
            return labels;
        }

        public static List<int> ReadingOrder(IReadOnlyList<CellRect> rooms)
        {
            var order = new List<int>();
            var remaining = Enumerable.Range(0, rooms.Count).ToList();
            while (remaining.Count > 0)
            {
                CellRect top = rooms[remaining.OrderByDescending(index => rooms[index].YMax).First()];
                var row = remaining.Where(index => IsInRow(top, rooms[index]))
                    .OrderBy(index => CenterX2(rooms[index]))
                    .ToList();
                order.AddRange(row);
                remaining.RemoveAll(row.Contains);
            }
            return order;
        }

        private static void LabelPair(RoomTypeInfo type, IReadOnlyList<CellRect> rooms, SpaceLabel[] labels)
        {
            bool firstIsLeft = CenterX2(rooms[0]) <= CenterX2(rooms[1]);
            labels[firstIsLeft ? 0 : 1] = SpaceLabel.Left(type.Id);
            labels[firstIsLeft ? 1 : 0] = SpaceLabel.Right(type.Id);
        }

        private static void LabelNumbered(RoomTypeInfo type, IReadOnlyList<CellRect> rooms, SpaceLabel[] labels)
        {
            List<int> order = ReadingOrder(rooms);
            for (int i = 0; i < order.Count; i++) labels[order[i]] = SpaceLabel.Numbered(type.Id, i + 1);
        }

        private static bool IsInRow(CellRect top, CellRect room)
        {
            int centerY2 = room.YMin * 2 + room.Height - 1;
            return centerY2 >= top.YMin * 2 && centerY2 <= top.YMax * 2;
        }

        private static int CenterX2(CellRect room) => room.XMin * 2 + room.Width - 1;
    }
}
