using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Tests
{
    public sealed class TextSources : ICellSource
    {
        public const char Wall = '#';
        public const char Door = '+';
        public const char OpenSpace = '~';

        private readonly TextMap text;
        private readonly List<Connector> connectors = new List<Connector>();
        private readonly List<AuthoredSpace> authoredSpaces = new List<AuthoredSpace>();
        private readonly List<Hint> hints = new List<Hint>();

        public TextSources(TextMap text, CellLayout? layout = null)
        {
            this.text = text;
            Layout = layout ?? new CellLayout(0f, 0f, 1f);
            foreach (List<Cell> group in Groups(Door)) connectors.Add(Connector.Door(CellRect.Enclosing(group)));
            AddStairs();
            foreach (List<Cell> group in Groups(OpenSpace)) AddOpenSpace(CellRect.Enclosing(group), $"Open {authoredSpaces.Count}");
        }

        public CellLayout Layout { get; }
        public CellRect Bounds => text.Bounds;
        public IReadOnlyList<Connector> Connectors => connectors;
        public IReadOnlyList<AuthoredSpace> AuthoredSpaces => authoredSpaces;
        public IReadOnlyList<Hint> Hints => hints;

        public static GenerationResult Generate(string map, GenerationSettings settings = null) =>
            new TextSources(TextMap.Parse(map)).Generate(settings);

        public GenerationResult Generate(
            GenerationSettings settings = null,
            ISpaceNamer namer = null,
            IdentitySnapshot previous = null,
            OverrideData overrides = null) =>
            LocationGenerator.CreateDefault(namer).Generate(Input(settings, previous, overrides));

        public GenerationResult Generate(LocationGenerator generator, GenerationSettings settings = null) =>
            generator.Generate(Input(settings));

        public GenerationInput Input(GenerationSettings settings = null, IdentitySnapshot previous = null, OverrideData overrides = null) =>
            new GenerationInput(this, connectors, authoredSpaces, hints, settings, previous, overrides);

        public TextSources AddOpenSpace(CellRect area, string name, bool followsParentName = false)
        {
            authoredSpaces.Add(new AuthoredSpace(area, name, followsParentName));
            return this;
        }

        public TextSources AddHints(char symbol, string key)
        {
            foreach (Cell cell in text.CellsOf(symbol)) hints.Add(new Hint(cell, key));
            return this;
        }

        public TextSources AddStair(Cell a, Cell b, string sourceId = "")
        {
            connectors.Add(Connector.Stair(a, b, sourceId));
            return this;
        }

        public bool IsWalkable(Cell cell)
        {
            char symbol = text.At(cell);
            return symbol != Wall && symbol != ' ';
        }

        public bool IsVoid(Cell cell) => text.At(cell) == ' ';

        private IEnumerable<List<Cell>> Groups(char symbol)
        {
            bool[] visited = new bool[Bounds.Area];
            foreach (Cell cell in text.CellsOf(symbol).ToList())
            {
                if (!visited[Bounds.IndexOf(cell)]) yield return FloodFill.From(cell, Bounds, visited, next => text.At(next) == symbol);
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
