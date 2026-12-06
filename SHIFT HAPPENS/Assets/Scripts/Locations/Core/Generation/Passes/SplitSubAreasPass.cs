using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class SplitSubAreasPass : IGenerationPass
    {
        private readonly ISpaceNamer namer;

        public SplitSubAreasPass(ISpaceNamer namer)
        {
            this.namer = namer ?? throw new ArgumentNullException(nameof(namer));
        }

        public void Run(GenerationContext context)
        {
            if (context.Settings.SubAreaErosion <= 0) return;

            List<Hint> hints = HintCounter.PlaceAll(context);
            int count = context.Spaces.Count;
            for (int i = 0; i < count; i++)
            {
                if (CanSplit(context.Spaces[i])) Split(context, new SpaceId(i), hints);
            }
        }

        private static bool CanSplit(SpaceDraft draft) =>
            draft.Kind == SpaceKind.Closed && !draft.Authored && !draft.IsPart;

        private void Split(GenerationContext context, SpaceId room, List<Hint> hints)
        {
            SpaceDraft draft = context.Draft(room);
            List<List<Cell>> cores = FindCores(context, room, draft.Cells);
            if (cores.Count < 2) return;

            List<HashSet<Cell>> parts = GrowParts(draft.Cells, cores);
            int main = ChooseMain(hints, draft.Type, parts);
            var created = new List<SpaceId>();
            for (int i = 0; i < parts.Count; i++)
            {
                if (i != main) created.Add(CreatePart(context, room, parts[i], hints));
            }
            LinkParts(context, room, created);
        }

        private static List<List<Cell>> FindCores(GenerationContext context, SpaceId room, List<Cell> cells)
        {
            int radius = context.Settings.SubAreaErosion;
            var core = new HashSet<Cell>(cells.Where(cell => IsCore(context, room, cell, radius)));
            bool[] visited = context.NewMask();
            var cores = new List<List<Cell>>();
            foreach (Cell cell in core)
            {
                if (!visited[context.Bounds.IndexOf(cell)])
                {
                    List<Cell> component = FloodFill.From(cell, context.Bounds, visited, core.Contains);
                    if (component.Count >= context.Settings.MinSubAreaCore) cores.Add(component);
                }
            }
            return cores;
        }

        private static bool IsCore(GenerationContext context, SpaceId room, Cell cell, int radius)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (context.Grid.SpaceAt(new Cell(cell.X + dx, cell.Y + dy)) != room) return false;
                }
            }
            return true;
        }

        private static List<HashSet<Cell>> GrowParts(List<Cell> cells, List<List<Cell>> cores)
        {
            var inside = new HashSet<Cell>(cells);
            var owner = new Dictionary<Cell, int>();
            var open = new Queue<Cell>();
            for (int i = 0; i < cores.Count; i++)
            {
                foreach (Cell cell in cores[i])
                {
                    owner[cell] = i;
                    open.Enqueue(cell);
                }
            }

            while (open.Count > 0)
            {
                Cell cell = open.Dequeue();
                foreach (Cell step in Cell.Neighbours)
                {
                    Cell next = cell + step;
                    if (inside.Contains(next) && !owner.ContainsKey(next))
                    {
                        owner[next] = owner[cell];
                        open.Enqueue(next);
                    }
                }
            }

            var parts = cores.Select(_ => new HashSet<Cell>()).ToList();
            foreach (KeyValuePair<Cell, int> pair in owner) parts[pair.Value].Add(pair.Key);
            return parts;
        }

        private static int ChooseMain(List<Hint> hints, RoomTypeInfo type, List<HashSet<Cell>> parts)
        {
            int best = 0;
            float bestScore = float.MinValue;
            for (int i = 0; i < parts.Count; i++)
            {
                float score = type == null ? 0f : HintCounter.CountIn(hints, parts[i]).Sum(pair => pair.Value * type.WeightOf(pair.Key));
                bool better = score > bestScore || (Math.Abs(score - bestScore) < 0.0001f && parts[i].Count > parts[best].Count);
                if (better)
                {
                    best = i;
                    bestScore = score;
                }
            }
            return best;
        }

        private SpaceId CreatePart(GenerationContext context, SpaceId room, HashSet<Cell> cells, List<Hint> hints)
        {
            SpaceDraft parent = context.Draft(room);
            var id = new SpaceId(context.Spaces.Count);
            Dictionary<string, int> counts = HintCounter.CountIn(hints, cells);

            context.Spaces.Add(new SpaceDraft(parent.Floor, cells)
            {
                Kind = SpaceKind.Open,
                Parent = room,
                IsPart = true,
                Type = namer.Choose(new SpaceNameFacts(SpaceKind.Open, cells.Count, counts))
            });

            parent.Cells.RemoveAll(cells.Contains);
            foreach (Cell cell in cells) context.Grid.SetSpace(cell, id);
            SpaceLinks.RelinkMovedEnds(context, room, id);
            return id;
        }

        private static void LinkParts(GenerationContext context, SpaceId room, List<SpaceId> parts)
        {
            foreach (SpaceId part in parts) SpaceLinks.TryAddOpening(context, room, part);
            for (int i = 0; i < parts.Count; i++)
            {
                for (int j = i + 1; j < parts.Count; j++) SpaceLinks.TryAddOpening(context, parts[i], parts[j]);
            }
        }
    }
}
