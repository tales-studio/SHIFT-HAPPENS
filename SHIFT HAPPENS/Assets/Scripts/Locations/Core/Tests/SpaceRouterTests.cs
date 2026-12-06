using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace ShiftHappens.Locations.Tests
{
    public class SpaceRouterTests
    {
        private const string Building = @"
            ###########
            #a..#b....#
            ##+###+####
            #h.......1#
            ###+#######
            #c........#
            ###########

            ###########
            #u.......1#
            ###########";

        [Test]
        public void Route_GoesRoomToRoomThroughDoorsAndStairs()
        {
            TextMap text = TextMap.Parse(Building);
            LocationMap map = TextSources.Generate(Building).Map;
            var router = new SpaceRouter(map);

            Assert.IsTrue(router.TryFindRoute(map.SpaceAt(text.Find('a')), map.SpaceAt(text.Find('u')), null, out List<int> route));

            CollectionAssert.AreEqual(new[] { ConnectionKind.Door, ConnectionKind.Stair }, route.Select(i => map.Connections[i].Kind));
            Assert.AreEqual(map.SpaceAt(text.Find('h')), router.SideBefore(map.SpaceAt(text.Find('a')), route, 1));
        }

        [Test]
        public void Route_SkipsConnectionsItMayNotUse()
        {
            TextMap text = TextMap.Parse(Building);
            LocationMap map = TextSources.Generate(Building).Map;
            var router = new SpaceRouter(map);
            SpaceId room = map.SpaceAt(text.Find('a'));
            int door = map.ConnectionsOf(room).Single();

            bool found = router.TryFindRoute(map.SpaceAt(text.Find('h')), room, (index, _) => index != door, out List<int> route);

            Assert.IsFalse(found);
            Assert.IsEmpty(route);
        }

        [Test]
        public void Route_ToTheSameSpaceIsEmpty()
        {
            TextMap text = TextMap.Parse(Building);
            LocationMap map = TextSources.Generate(Building).Map;

            Assert.IsTrue(new SpaceRouter(map).TryFindRoute(map.SpaceAt(text.Find('c')), map.SpaceAt(text.Find('c')), null, out List<int> route));
            Assert.IsEmpty(route);
        }
    }
}
