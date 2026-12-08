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
            int maxOpening = context.Settings.SubAreaOpeningWidth;
            if (maxOpening <= 0) return;

            int minArea = Math.Max(context.Settings.MinSpaceArea, context.Settings.MinRoomArea);
            List<Hint> hints = HintCounter.PlaceAll(context);
            int count = context.Spaces.Count;
            for (int i = 0; i < count; i++)
            {
                if (CanSplit(context.Spaces[i])) Split(context, new SpaceId(i), maxOpening, minArea, hints);
            }
        }

        private static bool CanSplit(SpaceDraft draft) =>
            draft.Kind == SpaceKind.Closed && !draft.Authored && !draft.IsPart;

        private void Split(GenerationContext context, SpaceId room, int maxOpening, int minArea, List<Hint> hints)
        {
            SpaceDraft draft = context.Draft(room);
            List<HashSet<Cell>> parts = SplitIntoRectangles(draft.Cells, maxOpening, minArea);
            if (parts.Count < 2) return;

            int main = ChooseMain(hints, draft.Type, parts);
            var created = new List<SpaceId>();
            for (int i = 0; i < parts.Count; i++)
            {
                if (i != main) created.Add(CreatePart(context, room, parts[i], hints));
            }
            LinkParts(context, room, created);
        }

        private static List<HashSet<Cell>> SplitIntoRectangles(IReadOnlyList<Cell> cells, int maxOpening, int minArea)
        {
            var result = new List<HashSet<Cell>>();
            var queue = new Queue<HashSet<Cell>>();
            queue.Enqueue(new HashSet<Cell>(cells));

            while (queue.Count > 0)
            {
                HashSet<Cell> region = queue.Dequeue();
                if (TryBestCut(region, maxOpening, minArea, out HashSet<Cell> first, out HashSet<Cell> second))
                {
                    queue.Enqueue(first);
                    queue.Enqueue(second);
                }
                else
                {
                    result.Add(region);
                }
            }
            return result;
        }

        private static bool TryBestCut(HashSet<Cell> region, int maxOpening, int minArea, out HashSet<Cell> first, out HashSet<Cell> second)
        {
            first = null;
            second = null;
            CellRect bounds = BoundsOf(region);
            if (region.Count == bounds.Area) return false;

            int bestScore = int.MaxValue;
            bool bestHorizontal = false;
            int bestCut = 0;

            EvaluateAxis(region, bounds.YMin, bounds.YMax, bounds.XMin, bounds.XMax, true, maxOpening, minArea, ref bestScore, ref bestHorizontal, ref bestCut);
            EvaluateAxis(region, bounds.XMin, bounds.XMax, bounds.YMin, bounds.YMax, false, maxOpening, minArea, ref bestScore, ref bestHorizontal, ref bestCut);
            if (bestScore == int.MaxValue) return false;

            Partition(region, bestHorizontal, bestCut, out first, out second);
            return true;
        }

        private static void EvaluateAxis(
            HashSet<Cell> region, int pMin, int pMax, int sMin, int sMax, bool horizontal,
            int maxOpening, int minArea, ref int bestScore, ref bool bestHorizontal, ref int bestCut)
        {
            int bandStart = -1;
            int bandMaxRun = 0;
            for (int p = pMin + 1; p <= pMax; p++)
            {
                int lineMaxRun = p < pMax ? MaxRunOnLine(region, p, sMin, sMax, horizontal) : 0;
                if (lineMaxRun > 0 && lineMaxRun <= maxOpening)
                {
                    bandMaxRun = bandStart < 0 ? lineMaxRun : Math.Max(bandMaxRun, lineMaxRun);
                    if (bandStart < 0) bandStart = p;
                    continue;
                }

                if (bandStart < 0) continue;

                int cut = (bandStart + p - 1) / 2;
                if (TryCutScore(region, horizontal, cut, minArea, bandMaxRun, out int score) && score < bestScore)
                {
                    bestScore = score;
                    bestHorizontal = horizontal;
                    bestCut = cut;
                }
                bandStart = -1;
                bandMaxRun = 0;
            }
        }

        private static int MaxRunOnLine(HashSet<Cell> region, int p, int sMin, int sMax, bool horizontal)
        {
            int maxRun = 0;
            int run = 0;
            for (int s = sMin; s <= sMax + 1; s++)
            {
                bool inside = s <= sMax && region.Contains(horizontal ? new Cell(s, p) : new Cell(p, s));
                if (inside) run++;
                else
                {
                    maxRun = Math.Max(maxRun, run);
                    run = 0;
                }
            }
            return maxRun;
        }

        private static bool TryCutScore(HashSet<Cell> region, bool horizontal, int cut, int minArea, int bandMaxRun, out int score)
        {
            score = 0;
            Partition(region, horizontal, cut, out HashSet<Cell> first, out HashSet<Cell> second);
            if (first.Count < minArea || second.Count < minArea) return false;
            if (!IsConnected(first) || !IsConnected(second)) return false;

            score = bandMaxRun * 10000 + Math.Abs(first.Count - second.Count);
            return true;
        }

        private static void Partition(HashSet<Cell> region, bool horizontal, int cut, out HashSet<Cell> first, out HashSet<Cell> second)
        {
            first = new HashSet<Cell>();
            second = new HashSet<Cell>();
            foreach (Cell cell in region)
            {
                int coord = horizontal ? cell.Y : cell.X;
                if (coord <= cut) first.Add(cell);
                else second.Add(cell);
            }
        }

        private static bool IsConnected(HashSet<Cell> cells)
        {
            if (cells.Count <= 1) return true;

            var visited = new HashSet<Cell>();
            var queue = new Queue<Cell>();
            Cell start = cells.First();
            visited.Add(start);
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                Cell current = queue.Dequeue();
                foreach (Cell step in Cell.Neighbours)
                {
                    Cell next = current + step;
                    if (cells.Contains(next) && visited.Add(next)) queue.Enqueue(next);
                }
            }
            return visited.Count == cells.Count;
        }

        private static CellRect BoundsOf(HashSet<Cell> cells)
        {
            int xMin = int.MaxValue;
            int xMax = int.MinValue;
            int yMin = int.MaxValue;
            int yMax = int.MinValue;
            foreach (Cell cell in cells)
            {
                if (cell.X < xMin) xMin = cell.X;
                if (cell.X > xMax) xMax = cell.X;
                if (cell.Y < yMin) yMin = cell.Y;
                if (cell.Y > yMax) yMax = cell.Y;
            }
            return new CellRect(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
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

            parent.RemoveCells(cells.Contains);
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
