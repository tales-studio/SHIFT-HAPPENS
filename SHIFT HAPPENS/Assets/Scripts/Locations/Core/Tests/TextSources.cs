using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Generation;

namespace ShiftHappens.Locations.Tests
{
    public sealed class TextSources : ICellSource, IConnectorSource
    {
        public const char Wall = '#';
        public const char Door = '+';

        private readonly TextMap text;
        private readonly List<Connector> connectors = new List<Connector>();

        public TextSources(TextMap text, CellLayout? layout = null)
        {
            this.text = text;
            Layout = layout ?? new CellLayout(0f, 0f, 1f);
            AddDoors();
            AddStairs();
        }

        public CellLayout Layout { get; }
        public CellRect Bounds => text.Bounds;
        public IReadOnlyList<Connector> Connectors => connectors;

        public static GenerationResult Generate(string map, GenerationSettings settings = null)
        {
            var sources = new TextSources(TextMap.Parse(map));
            return LocationGenerator.CreateDefault().Generate(sources, sources, settings);
        }

        public bool IsWalkable(Cell cell)
        {
            char symbol = text.At(cell);
            return symbol != Wall && symbol != ' ';
        }

        private void AddDoors()
        {
            bool[] visited = new bool[Bounds.Area];
            foreach (Cell cell in text.CellsOf(Door))
            {
                if (!visited[Bounds.IndexOf(cell)])
                {
                    List<Cell> group = FloodFill.From(cell, Bounds, visited, next => text.At(next) == Door);
                    connectors.Add(Connector.Door(CellRect.Enclosing(group)));
                }
            }
        }

        private void AddStairs()
        {
            for (char digit = '1'; digit <= '9'; digit++)
            {
                Cell[] ends = text.CellsOf(digit).OrderBy(cell => cell.Y).ThenBy(cell => cell.X).ToArray();
                if (ends.Length == 2) connectors.Add(Connector.Stair(ends[0], ends[1]));
            }
        }
    }
}
