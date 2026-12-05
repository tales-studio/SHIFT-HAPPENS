using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class MergeSmallSpacesPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            if (context.Settings.MinRoomArea <= 0) return;

            var removed = new bool[context.Spaces.Count];
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int i = 0; i < context.Spaces.Count; i++)
                {
                    if (!removed[i] && TryMerge(context, new SpaceId(i)))
                    {
                        removed[i] = true;
                        merged = true;
                    }
                }
            }
            Compact(context, removed);
        }

        private static bool TryMerge(GenerationContext context, SpaceId small)
        {
            if (context.Draft(small).Cells.Count >= context.Settings.MinRoomArea) return false;

            var links = context.Connections.Where(connection => connection.Touches(small)).ToList();
            if (links.Count == 0 || links.Any(connection => connection.Kind != ConnectionKind.Door)) return false;

            var neighbours = links.Select(connection => connection.Other(small)).Distinct().ToList();
            if (neighbours.Count != 1) return false;

            Merge(context, small, neighbours[0], links);
            return true;
        }

        private static void Merge(GenerationContext context, SpaceId small, SpaceId target, List<Connection> links)
        {
            SpaceDraft into = context.Draft(target);
            SpaceDraft from = context.Draft(small);

            foreach (Connection link in links)
            {
                context.Connections.Remove(link);
                if (link.Source >= 0 && link.Source < context.Connectors.Count) TakeDoorCells(context, context.Connectors[link.Source].Area, target, into);
            }

            foreach (Cell cell in from.Cells) context.Grid.SetSpace(cell, target);
            into.Cells.AddRange(from.Cells);
            from.Cells.Clear();
        }

        private static void TakeDoorCells(GenerationContext context, CellRect area, SpaceId target, SpaceDraft into)
        {
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                if (context.IsWalkable(cell) && context.Grid.SpaceAt(cell) == SpaceId.None)
                {
                    context.Grid.SetSpace(cell, target);
                    into.Cells.Add(cell);
                }
            }
        }

        private static void Compact(GenerationContext context, bool[] removed)
        {
            if (!removed.Any(flag => flag)) return;

            var newIds = new int[removed.Length];
            var kept = new List<SpaceDraft>();
            for (int i = 0; i < removed.Length; i++)
            {
                newIds[i] = removed[i] ? -1 : kept.Count;
                if (!removed[i]) kept.Add(context.Spaces[i]);
            }

            context.Spaces.Clear();
            context.Spaces.AddRange(kept);
            for (int index = 0; index < context.Bounds.Area; index++)
            {
                Cell cell = context.Bounds.CellAt(index);
                SpaceId space = context.Grid.SpaceAt(cell);
                if (space.IsValid) context.Grid.SetSpace(cell, new SpaceId(newIds[space.Value]));
            }

            for (int i = 0; i < context.Connections.Count; i++)
            {
                Connection c = context.Connections[i];
                context.Connections[i] = new Connection(c.Kind, new SpaceId(newIds[c.A.Value]), new SpaceId(newIds[c.B.Value]), c.CellA, c.CellB, c.Source);
            }
        }
    }
}
