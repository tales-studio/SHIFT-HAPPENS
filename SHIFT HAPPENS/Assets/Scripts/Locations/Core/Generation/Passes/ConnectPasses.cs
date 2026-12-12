using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Generation.Passes
{
    public sealed class FindConnectionsPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            for (int i = 0; i < context.Connectors.Count; i++)
            {
                Connector connector = context.Connectors[i];
                if (connector.Kind == ConnectionKind.Stair) ConnectStair(context, connector, i);
                else ConnectDoor(context, connector, i);
            }
        }

        private static void ConnectDoor(GenerationContext context, Connector door, int source)
        {
            Dictionary<SpaceId, Cell> sides = FindSides(context, door.Area);
            Cell corner = new Cell(door.Area.XMin, door.Area.YMin);

            if (sides.Count == 2) AddDoor(context, sides, source);
            else if (sides.Count == 1) context.ClaimFreeCells(door.Area, sides.Keys.First());
            else if (sides.Count == 0) context.Report("Door touches no space", corner);
            else context.Report($"Door touches {sides.Count} spaces", corner);
        }

        private static void AddDoor(GenerationContext context, Dictionary<SpaceId, Cell> sides, int source)
        {
            SpaceId[] spaces = sides.Keys.OrderBy(id => id.Value).ToArray();
            SpaceId a = spaces[0];
            SpaceId b = spaces[1];
            string sourceId = context.Connectors[source].SourceId;
            context.Connections.Add(new Connection(ConnectionKind.Door, a, b, sides[a], sides[b], source, sourceId));
        }

        private static Dictionary<SpaceId, Cell> FindSides(GenerationContext context, CellRect area)
        {
            var sides = new Dictionary<SpaceId, Cell>();
            for (int index = 0; index < area.Area; index++)
            {
                Cell cell = area.CellAt(index);
                foreach (Cell step in Cell.Neighbours) KeepNearest(context, area, cell + step, sides);
            }
            return sides;
        }

        private static void KeepNearest(GenerationContext context, CellRect area, Cell cell, Dictionary<SpaceId, Cell> sides)
        {
            if (area.Contains(cell)) return;

            SpaceId space = context.Grid.SpaceAt(cell);
            if (!space.IsValid) return;

            if (!sides.TryGetValue(space, out Cell best) || area.CenterDistance(cell) < area.CenterDistance(best))
            {
                sides[space] = cell;
            }
        }

        private static void ConnectStair(GenerationContext context, Connector stair, int source)
        {
            SpaceId a = SpaceLinks.SpaceAtOrNear(context, stair.CellA);
            SpaceId b = SpaceLinks.SpaceAtOrNear(context, stair.CellB);

            if (!a.IsValid) context.Report("Stair end has no space", stair.CellA);
            else if (!b.IsValid) context.Report("Stair end has no space", stair.CellB);
            else if (a == b) context.Report("Stair ends are in the same space", stair.CellA);
            else context.Connections.Add(Connection.Stair(a, b, stair.CellA, stair.CellB, source, stair.SourceId));
        }
    }

    public sealed class MergeSmallSpacesPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            if (context.Settings.MinRoomArea <= 0) return;

            SpaceMerger.MergeUntilStable(context, small => TargetOf(context, small));
        }

        private static SpaceId TargetOf(GenerationContext context, SpaceId small) =>
            context.Draft(small).Cells.Count < context.Settings.MinRoomArea
                ? SpaceLinks.OnlyDoorNeighbour(context, small)
                : SpaceId.None;
    }

    public sealed class AddOpenSpacesPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            foreach (AuthoredSpace authored in context.AuthoredSpaces.OrderByDescending(space => space.Area.Area))
            {
                Add(context, authored);
            }
        }

        private static void Add(GenerationContext context, AuthoredSpace authored)
        {
            Cell corner = new Cell(authored.Area.XMin, authored.Area.YMin);
            Dictionary<SpaceId, int> owners = CountOwners(context, authored.Area);
            if (owners.Count == 0)
            {
                context.Report($"Open space '{authored.Name}' covers no space", corner);
                return;
            }

            SpaceId parent = owners.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key.Value).First().Key;
            if (owners.Count > 1) context.Report($"Open space '{authored.Name}' crosses into another space", corner);

            SpaceDraft parentDraft = context.Draft(parent);
            if (owners[parent] >= parentDraft.Cells.Count)
            {
                context.Report($"Open space '{authored.Name}' covers its whole parent", corner);
                return;
            }

            SpaceId child = Carve(context, authored, parent);
            SpaceLinks.RelinkMovedEnds(context, parent, child);
            if (!SpaceLinks.TryAddOpening(context, parent, child))
            {
                context.Report($"Open space '{authored.Name}' doesn't touch its parent", corner);
            }
        }

        private static Dictionary<SpaceId, int> CountOwners(GenerationContext context, CellRect area)
        {
            var owners = new Dictionary<SpaceId, int>();
            foreach (Cell cell in CellsIn(area))
            {
                SpaceId space = context.Grid.SpaceAt(cell);
                if (space.IsValid) owners[space] = owners.TryGetValue(space, out int count) ? count + 1 : 1;
            }
            return owners;
        }

        private static SpaceId Carve(GenerationContext context, AuthoredSpace authored, SpaceId parent)
        {
            SpaceDraft parentDraft = context.Draft(parent);
            var cells = CellsIn(authored.Area).Where(cell => context.Grid.SpaceAt(cell) == parent).ToList();
            var id = new SpaceId(context.Spaces.Count);

            context.Spaces.Add(new SpaceDraft(parentDraft.Floor, cells)
            {
                Kind = SpaceKind.Open,
                Parent = parent,
                Authored = true,
                IsPart = authored.FollowsParentName,
                AuthoredName = authored.Name,
                Name = authored.Name
            });

            var taken = new HashSet<Cell>(cells);
            parentDraft.RemoveCells(taken.Contains);
            foreach (Cell cell in cells) context.Grid.SetSpace(cell, id);
            return id;
        }

        private static IEnumerable<Cell> CellsIn(CellRect area)
        {
            for (int index = 0; index < area.Area; index++) yield return area.CellAt(index);
        }
    }

    public sealed class SplitDoorCellsPass : IGenerationPass
    {
        public void Run(GenerationContext context)
        {
            foreach (Connection connection in context.Connections)
            {
                if (connection.Kind == ConnectionKind.Door && connection.Source >= 0 && connection.Source < context.Connectors.Count)
                {
                    Split(context, connection, context.Connectors[connection.Source].Area);
                }
            }
        }

        private static void Split(GenerationContext context, Connection door, CellRect area)
        {
            foreach (Cell cell in context.FreeWalkableCellsIn(area)) context.Claim(cell, NearerSide(door, cell));
        }

        private static SpaceId NearerSide(Connection door, Cell cell) =>
            Distance(cell, door.CellA) <= Distance(cell, door.CellB) ? door.A : door.B;

        private static int Distance(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }
}
