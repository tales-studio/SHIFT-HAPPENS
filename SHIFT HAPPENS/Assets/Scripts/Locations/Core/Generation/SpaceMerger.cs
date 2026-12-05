using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation
{
    public static class SpaceMerger
    {
        public static void Merge(GenerationContext context, SpaceId from, SpaceId into)
        {
            SpaceDraft source = context.Draft(from);
            SpaceDraft target = context.Draft(into);

            foreach (Connection link in context.Connections.Where(connection => connection.Touches(from)).ToList())
            {
                context.Connections.Remove(link);
                if (link.Other(from) == into && link.Source >= 0 && link.Source < context.Connectors.Count)
                {
                    TakeConnectorCells(context, context.Connectors[link.Source].Area, into, target);
                }
                else if (link.Other(from) != into)
                {
                    context.Connections.Add(link.Relink(from, into));
                }
            }

            foreach (Cell cell in source.Cells) context.Grid.SetSpace(cell, into);
            target.Cells.AddRange(source.Cells);
            source.Cells.Clear();
        }

        public static void Compact(GenerationContext context, bool[] removed)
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
            foreach (SpaceDraft draft in kept)
            {
                if (draft.Parent.IsValid) draft.Parent = new SpaceId(newIds[draft.Parent.Value]);
            }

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

        private static void TakeConnectorCells(GenerationContext context, CellRect area, SpaceId into, SpaceDraft target)
        {
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                if (context.IsWalkable(cell) && context.Grid.SpaceAt(cell) == SpaceId.None)
                {
                    context.Grid.SetSpace(cell, into);
                    target.Cells.Add(cell);
                }
            }
        }
    }
}
