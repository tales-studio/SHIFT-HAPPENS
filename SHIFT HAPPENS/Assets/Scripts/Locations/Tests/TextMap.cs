using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Tests
{
    public sealed class TextMap
    {
        private readonly string[] rows;
        private readonly char[] letters;

        private TextMap(string[] rows)
        {
            this.rows = rows;
            Width = rows.Length == 0 ? 0 : rows.Max(row => row.Length);
            Height = rows.Length;
            letters = rows.SelectMany(row => row).Where(char.IsLetter).Distinct().OrderBy(c => c).ToArray();
        }

        public int Width { get; }
        public int Height { get; }
        public CellRect Bounds => new CellRect(0, 0, Width, Height);
        public IReadOnlyList<char> Letters => letters;

        public static TextMap Parse(string text)
        {
            var lines = text.Replace("\r", string.Empty).Split('\n').ToList();
            TrimBlankEnds(lines);
            int indent = lines.Where(line => line.Trim().Length > 0).Select(IndentOf).DefaultIfEmpty(0).Min();
            return new TextMap(lines.Select(line => line.Length > indent ? line.Substring(indent).TrimEnd() : string.Empty).ToArray());
        }

        public char At(Cell cell)
        {
            if (!Bounds.Contains(cell)) return ' ';

            string row = rows[Height - 1 - cell.Y];
            return cell.X < row.Length ? row[cell.X] : ' ';
        }

        public IEnumerable<Cell> CellsOf(char symbol)
        {
            for (int index = 0; index < Bounds.Area; index++)
            {
                Cell cell = Bounds.CellAt(index);
                if (At(cell) == symbol) yield return cell;
            }
        }

        public Cell Find(char symbol) => CellsOf(symbol).First();

        public SpaceId IdOf(char letter)
        {
            int index = Array.IndexOf(letters, letter);
            if (index < 0) throw new ArgumentException($"'{letter}' is not on the map.");

            return new SpaceId(index);
        }

        public LocationMap ToMap(
            IReadOnlyDictionary<char, int> floors = null,
            IReadOnlyDictionary<char, char> parents = null,
            IEnumerable<Connection> connections = null,
            CellLayout? layout = null)
        {
            int floorCount = letters.Length == 0 ? 0 : letters.Max(letter => FloorOf(letter, floors)) + 1;
            var grid = new SpaceGrid(Bounds);
            var spaces = letters.Select(letter => BuildSpace(letter, floors, parents, grid)).ToList();
            return new LocationMap(layout ?? new CellLayout(0f, 0f, 1f), grid, spaces, connections, floorCount);
        }

        private LocationSpace BuildSpace(char letter, IReadOnlyDictionary<char, int> floors, IReadOnlyDictionary<char, char> parents, SpaceGrid grid)
        {
            SpaceId id = IdOf(letter);
            var floor = new FloorId(FloorOf(letter, floors));
            var cells = CellsOf(letter).ToList();
            foreach (Cell cell in cells)
            {
                grid.SetSpace(cell, id);
                grid.SetFloor(cell, floor);
            }

            SpaceKind kind = char.IsUpper(letter) ? SpaceKind.Closed : SpaceKind.Open;
            SpaceId parent = parents != null && parents.TryGetValue(letter, out char parentLetter) ? IdOf(parentLetter) : SpaceId.None;
            return new LocationSpace(id, floor, kind, parent, letter.ToString(), cells);
        }

        private static int FloorOf(char letter, IReadOnlyDictionary<char, int> floors) =>
            floors != null && floors.TryGetValue(letter, out int floor) ? floor : 0;

        private static int IndentOf(string line) => line.Length - line.TrimStart().Length;

        private static void TrimBlankEnds(List<string> lines)
        {
            while (lines.Count > 0 && lines[0].Trim().Length == 0) lines.RemoveAt(0);
            while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0) lines.RemoveAt(lines.Count - 1);
        }
    }
}
