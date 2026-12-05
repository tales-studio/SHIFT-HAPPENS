using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Shapes;

namespace ShiftHappens.Locations.Tests
{
    public class ShapeTests
    {
        private const string RoomOverHallway = @"
            #######
            #a....#
            ###+###
            #h..b.#
            #######";

        [Test]
        public void SouthWall_WallBetweenTwoSpacesBelongsToTheOneBelow()
        {
            TextMap text = TextMap.Parse(RoomOverHallway);
            LocationMap map = TextSources.Generate(RoomOverHallway).Map;
            var rule = new SouthWallOwnership();
            SpaceId room = map.SpaceAt(text.Find('a'));
            SpaceId hallway = map.SpaceAt(text.Find('h'));

            Assert.AreEqual(hallway, rule.OwnerOf(map, new Cell(1, 2)));
            Assert.AreEqual(room, rule.OwnerOf(map, new Cell(1, 4)));
            Assert.AreEqual(hallway, rule.OwnerOf(map, new Cell(1, 0)));
            Assert.AreEqual(room, rule.OwnerOf(map, new Cell(0, 3)));
            Assert.AreEqual(room, rule.OwnerOf(map, text.Find('a')));
        }

        [Test]
        public void SouthWall_FarFromEverySpaceHasNoOwner()
        {
            LocationMap map = TextSources.Generate(RoomOverHallway).Map;

            Assert.AreEqual(SpaceId.None, new SouthWallOwnership(2).OwnerOf(map, new Cell(40, 40)));
        }

        [Test]
        public void RectMerger_RectangleBecomesOneRect()
        {
            List<CellRect> rects = RectMerger.Merge(CellsOf(new CellRect(2, 3, 4, 5)));

            CollectionAssert.AreEqual(new[] { new CellRect(2, 3, 4, 5) }, rects);
        }

        [Test]
        public void RectMerger_LShapeBecomesTwoRectsCoveringEveryCell()
        {
            var cells = CellsOf(new CellRect(0, 0, 4, 2)).Concat(CellsOf(new CellRect(0, 2, 2, 3))).ToList();
            List<CellRect> rects = RectMerger.Merge(cells);

            Assert.AreEqual(2, rects.Count);
            Assert.AreEqual(cells.Count, rects.Sum(rect => rect.Area));
            CollectionAssert.AreEquivalent(cells, rects.SelectMany(CellsOf));
        }

        [Test]
        public void RectMerger_RoomShapeFromAMap()
        {
            LocationMap map = TextSources.Generate(@"
                ########
                #a.....#
                #...####
                #...#
                #####").Map;
            LocationSpace room = map.Spaces.Single();
            List<CellRect> rects = RectMerger.Merge(room.Cells);

            Assert.AreEqual(room.Area, rects.Sum(rect => rect.Area));
            Assert.LessOrEqual(rects.Count, 2);
        }

        [Test]
        public void Outline_RectangleIsFourCornersCounterClockwise()
        {
            List<Cell[]> loops = FloorOutline.Trace(CellsOf(new CellRect(1, 1, 3, 2)));

            Assert.AreEqual(1, loops.Count);
            CollectionAssert.AreEquivalent(new[] { new Cell(1, 1), new Cell(4, 1), new Cell(4, 3), new Cell(1, 3) }, loops[0]);
            Assert.AreEqual(6, FloorOutline.SignedArea(loops[0]));
        }

        [Test]
        public void Outline_LShapeHasSixCorners()
        {
            var cells = CellsOf(new CellRect(0, 0, 4, 2)).Concat(CellsOf(new CellRect(0, 2, 2, 3)));
            List<Cell[]> loops = FloorOutline.Trace(cells);

            Assert.AreEqual(1, loops.Count);
            Assert.AreEqual(6, loops[0].Length);
            Assert.AreEqual(14, FloorOutline.SignedArea(loops[0]));
        }

        [Test]
        public void Outline_HolesAreFilledUnlessAskedToKeepThem()
        {
            var ring = CellsOf(new CellRect(0, 0, 3, 3)).Where(cell => cell != new Cell(1, 1)).ToList();

            Assert.AreEqual(1, FloorOutline.Trace(ring).Count);
            List<Cell[]> both = FloorOutline.Trace(ring, fillHoles: false);
            Assert.AreEqual(2, both.Count);
            Assert.AreEqual(1, both.Count(loop => FloorOutline.SignedArea(loop) < 0));
        }

        [Test]
        public void Outline_CellsTouchingOnlyAtACornerMakeTwoLoops()
        {
            List<Cell[]> loops = FloorOutline.Trace(new[] { new Cell(0, 0), new Cell(1, 1) });

            Assert.AreEqual(2, loops.Count);
            Assert.IsTrue(loops.All(loop => loop.Length == 4));
        }

        [Test]
        public void Outline_OfAFloorUsesOnlyThatFloorAndItsPadding()
        {
            LocationMap map = TextSources.Generate(@"
                #######
                #u...1#
                #######

                #######
                #d...1#
                #######").Map;
            List<Cell[]> loops = FloorOutline.Of(map, map.Bounds, new FloorId(0), padding: 1);

            Assert.AreEqual(1, loops.Count);
            CollectionAssert.AreEquivalent(new[] { new Cell(0, 0), new Cell(7, 0), new Cell(7, 3), new Cell(0, 3) }, loops[0]);
        }

        private static IEnumerable<Cell> CellsOf(CellRect rect) => Enumerable.Range(0, rect.Area).Select(rect.CellAt);
    }
}
