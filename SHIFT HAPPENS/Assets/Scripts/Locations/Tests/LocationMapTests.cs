using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace ShiftHappens.Locations.Tests
{
    public class LocationMapTests
    {
        private const string TwoRoomsAndHallway = @"
            #########
            #AAA#BBB#
            #AAA#BBB#
            ##+###+##
            #HHHHlll#
            #########";

        [Test]
        public void SpaceAt_ReturnsTheSpaceUnderEachCell()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = text.ToMap();

            Assert.AreEqual(text.IdOf('A'), map.SpaceAt(new Cell(1, 4)));
            Assert.AreEqual(text.IdOf('B'), map.SpaceAt(new Cell(7, 3)));
            Assert.AreEqual(text.IdOf('H'), map.SpaceAt(new Cell(1, 1)));
            Assert.AreEqual(text.IdOf('l'), map.SpaceAt(new Cell(6, 1)));
        }

        [Test]
        public void SpaceAt_WallsDoorsAndOutsideHaveNoSpace()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = text.ToMap();

            Assert.AreEqual(SpaceId.None, map.SpaceAt(new Cell(0, 0)));
            Assert.AreEqual(SpaceId.None, map.SpaceAt(text.Find('+')));
            Assert.AreEqual(SpaceId.None, map.SpaceAt(new Cell(-5, 40)));
        }

        [Test]
        public void SpaceAt_WorldPointUsesTheCellLayout()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = text.ToMap(layout: new CellLayout(-100f, 50f, 8f));

            Assert.AreEqual(text.IdOf('A'), map.SpaceAt(-100f + 8f * 2.5f, 50f + 8f * 4.5f));
            Assert.AreEqual(SpaceId.None, map.SpaceAt(-101f, 50f));
        }

        [Test]
        public void Space_KnowsItsKindAreaAndBounds()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = text.ToMap();
            LocationSpace room = map.Get(text.IdOf('A'));
            LocationSpace lobby = map.Get(text.IdOf('l'));

            Assert.AreEqual(SpaceKind.Closed, room.Kind);
            Assert.AreEqual(SpaceKind.Open, lobby.Kind);
            Assert.AreEqual(6, room.Area);
            Assert.AreEqual(new CellRect(1, 3, 3, 2), room.Bounds);
        }

        [Test]
        public void SpacesOn_GroupsSpacesByFloor()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = text.ToMap(floors: new Dictionary<char, int> { { 'B', 1 } });

            Assert.AreEqual(2, map.FloorCount);
            CollectionAssert.AreEquivalent(new[] { text.IdOf('A'), text.IdOf('H'), text.IdOf('l') }, map.SpacesOn(new FloorId(0)));
            CollectionAssert.AreEquivalent(new[] { text.IdOf('B') }, map.SpacesOn(new FloorId(1)));
            Assert.AreEqual(new FloorId(1), map.FloorAt(new Cell(6, 4)));
            Assert.IsEmpty(map.SpacesOn(new FloorId(7)));
        }

        [Test]
        public void RootOf_OpenSpaceFollowsItsParent()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = text.ToMap(parents: new Dictionary<char, char> { { 'l', 'H' } });

            Assert.AreEqual(text.IdOf('H'), map.RootOf(text.IdOf('l')));
            Assert.AreEqual(text.IdOf('A'), map.RootOf(text.IdOf('A')));
            CollectionAssert.AreEqual(new[] { text.IdOf('l') }, map.ChildrenOf(text.IdOf('H')));
        }

        [Test]
        public void ConnectionsOf_ListsEveryConnectionTouchingTheSpace()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            SpaceId a = text.IdOf('A');
            SpaceId b = text.IdOf('B');
            SpaceId h = text.IdOf('H');
            var connections = new[]
            {
                Connection.Door(a, h, new Cell(2, 2), 0),
                Connection.Door(b, h, new Cell(6, 2), 1)
            };
            LocationMap map = text.ToMap(connections: connections);

            CollectionAssert.AreEqual(new[] { 0 }, map.ConnectionsOf(a));
            CollectionAssert.AreEqual(new[] { 0, 1 }, map.ConnectionsOf(h));
            Assert.AreEqual(h, map.Connections[1].Other(b));
            Assert.AreEqual(SpaceId.None, map.Connections[1].Other(a));
        }

        [Test]
        public void Opening_KeepsOneCellOnEachSide()
        {
            var opening = Connection.Opening(new SpaceId(0), new SpaceId(3), new Cell(1, 1), new Cell(1, 2));

            Assert.AreEqual(new Cell(1, 1), opening.CellOn(new SpaceId(0)));
            Assert.AreEqual(new Cell(1, 2), opening.CellOn(new SpaceId(3)));
            Assert.AreEqual(ConnectionKind.Opening, opening.Kind);
        }

        [Test]
        public void Constructor_RejectsBrokenData()
        {
            var grid = new SpaceGrid(new CellRect(0, 0, 2, 2));
            var layout = new CellLayout(0f, 0f, 1f);
            var wrongId = new LocationSpace(new SpaceId(1), new FloorId(0), SpaceKind.Closed, SpaceId.None, "X", Array.Empty<Cell>());
            var unknownFloor = new LocationSpace(new SpaceId(0), new FloorId(3), SpaceKind.Closed, SpaceId.None, "X", Array.Empty<Cell>());
            var loopA = new LocationSpace(new SpaceId(0), new FloorId(0), SpaceKind.Open, new SpaceId(1), "A", Array.Empty<Cell>());
            var loopB = new LocationSpace(new SpaceId(1), new FloorId(0), SpaceKind.Open, new SpaceId(0), "B", Array.Empty<Cell>());

            Assert.Throws<ArgumentException>(() => new LocationMap(layout, grid, new[] { wrongId }, null, 1));
            Assert.Throws<ArgumentException>(() => new LocationMap(layout, grid, new[] { unknownFloor }, null, 1));
            Assert.Throws<ArgumentException>(() => new LocationMap(layout, grid, new[] { loopA, loopB }, null, 1));
            Assert.Throws<ArgumentException>(() => Connection.Door(new SpaceId(0), new SpaceId(0), new Cell(0, 0), 0));
        }
    }
}
