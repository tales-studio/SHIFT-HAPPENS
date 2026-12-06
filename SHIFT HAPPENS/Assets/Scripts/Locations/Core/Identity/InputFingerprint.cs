using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Identity
{
    public sealed class InputFingerprint
    {
        private const ulong Offset = 14695981039346656037UL;
        private const ulong Prime = 1099511628211UL;

        private ulong hash = Offset;

        public ulong Value => hash;

        public static ulong Of(GenerationInput input, IEnumerable<RoomTypeInfo> roomTypes = null) =>
            new InputFingerprint()
                .Add(LocationGenerator.Version)
                .AddCells(input.Cells)
                .AddUnordered(input.Connectors, AddConnector)
                .AddUnordered(input.AuthoredSpaces, (f, space) => f.Add(space.Area).Add(space.Name).Add(space.FollowsParentName))
                .AddUnordered(input.Hints, (f, hint) => f.Add(hint.Cell).Add(hint.Key))
                .AddSettings(input.Settings)
                .AddUnordered(input.Overrides.All, AddOverride)
                .AddUnordered(roomTypes ?? Array.Empty<RoomTypeInfo>(), AddRoomType)
                .Value;

        public InputFingerprint Add(byte value)
        {
            hash ^= value;
            hash *= Prime;
            return this;
        }

        public InputFingerprint Add(int value) =>
            Add((byte)value).Add((byte)(value >> 8)).Add((byte)(value >> 16)).Add((byte)(value >> 24));

        public InputFingerprint Add(ulong value) => Add((int)value).Add((int)(value >> 32));

        public InputFingerprint Add(bool value) => Add(value ? (byte)1 : (byte)0);

        public InputFingerprint Add(float value) => Add(BitConverter.SingleToInt32Bits(value));

        public InputFingerprint Add(Cell cell) => Add(cell.X).Add(cell.Y);

        public InputFingerprint Add(CellRect rect) => Add(rect.XMin).Add(rect.YMin).Add(rect.Width).Add(rect.Height);

        public InputFingerprint Add(string value)
        {
            string text = value ?? string.Empty;
            Add(text.Length);
            foreach (char c in text) Add((int)c);
            return this;
        }

        public InputFingerprint AddUnordered<T>(IEnumerable<T> items, Action<InputFingerprint, T> write)
        {
            ulong sum = 0;
            int count = 0;
            foreach (T item in items)
            {
                var single = new InputFingerprint();
                write(single, item);
                sum += single.Value;
                count++;
            }
            return Add(count).Add(sum);
        }

        private InputFingerprint AddCells(ICellSource cells)
        {
            Add(cells.Layout.OriginX).Add(cells.Layout.OriginY).Add(cells.Layout.CellSize).Add(cells.Bounds);
            for (int index = 0; index < cells.Bounds.Area; index++) AddCell(cells, cells.Bounds.CellAt(index));
            return this;
        }

        private void AddCell(ICellSource cells, Cell cell) => Add(cells.IsWalkable(cell)).Add(cells.IsVoid(cell));

        private InputFingerprint AddSettings(GenerationSettings settings) =>
            Add(settings.MinFloorArea).Add(settings.MinSpaceArea).Add(settings.MinIdentityOverlap).Add(settings.MinRoomArea).Add(settings.DropOutsideFloors).Add(settings.SubAreaErosion).Add(settings.MinSubAreaCore);

        private static void AddConnector(InputFingerprint f, Connector connector) =>
            f.Add((int)connector.Kind).Add(connector.Area).Add(connector.CellA).Add(connector.CellB);

        private static void AddOverride(InputFingerprint f, SpaceOverride entry) =>
            f.Add(entry.Key.Value).Add(entry.Name).Add(entry.TypeId).Add(entry.HasKind ? (int)entry.Kind.Value : -1);

        private static void AddRoomType(InputFingerprint f, RoomTypeInfo type) =>
            f.Add(type.Id).Add(type.Name).Add(type.LeftName).Add(type.RightName)
                .Add(type.AppliesToOpen)
                .AddUnordered(type.HintWeights.OrderBy(pair => pair.Key, StringComparer.Ordinal), (g, pair) => g.Add(pair.Key).Add(pair.Value));
    }
}
