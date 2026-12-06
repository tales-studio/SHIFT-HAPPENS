using System;
using System.Collections.Generic;

namespace ShiftHappens.Locations
{
    public sealed class SpaceRouter
    {
        private readonly ILocationQuery map;

        public SpaceRouter(ILocationQuery map)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
        }

        public bool TryFindRoute(SpaceId from, SpaceId to, Func<int, Connection, bool> canUse, out List<int> route)
        {
            route = new List<int>();
            if (!map.Contains(from) || !map.Contains(to)) return false;
            if (from == to) return true;

            var cameThrough = new Dictionary<SpaceId, int>();
            var visited = new HashSet<SpaceId> { from };
            var open = new Queue<SpaceId>();
            open.Enqueue(from);

            while (open.Count > 0 && !visited.Contains(to))
            {
                SpaceId current = open.Dequeue();
                foreach (int index in map.ConnectionsOf(current))
                {
                    Connection connection = map.Connections[index];
                    SpaceId next = connection.Other(current);
                    if (!visited.Contains(next) && (canUse == null || canUse(index, connection)))
                    {
                        visited.Add(next);
                        cameThrough[next] = index;
                        open.Enqueue(next);
                    }
                }
            }

            if (!visited.Contains(to)) return false;

            for (SpaceId cursor = to; cursor != from; cursor = map.Connections[cameThrough[cursor]].Other(cursor))
            {
                route.Add(cameThrough[cursor]);
            }
            route.Reverse();
            return true;
        }

        public SpaceId SideBefore(SpaceId from, IReadOnlyList<int> route, int step)
        {
            SpaceId current = from;
            for (int i = 0; i < step; i++) current = map.Connections[route[i]].Other(current);
            return current;
        }
    }
}
