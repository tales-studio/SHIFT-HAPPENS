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
        public void SouthWall_BatchCollectMatchesPerCellOwnerOf()
        {
            LocationMap map = TextSources.Generate(@"
                #############
                #a..#b..#c..#
                #...#...#...#
                ##+###+###+##
                #h....~~~...#
                #.....~~~...#
                #############").Map;
            var rule = new SouthWallOwnership(maxDepth: 4);
            var batchOwned = new Dictionary<Cell, SpaceId>();
            rule.CollectOwners(map, (cell, owner) => batchOwned[cell] = owner);

            for (int index = 0; index < map.Bounds.Area; index++)
            {
                Cell cell = map.Bounds.CellAt(index);
                if (map.SpaceAt(cell).IsValid)
                {
                    Assert.IsFalse(batchOwned.ContainsKey(cell), cell.ToString());
                    continue;
                }

                SpaceId expected = rule.OwnerOf(map, cell);
                SpaceId actual = batchOwned.TryGetValue(cell, out SpaceId found) ? found : SpaceId.None;
                Assert.AreEqual(expected, actual, cell.ToString());
            }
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

        private static IEnumerable<Cell> CellsOf(CellRect rect) => Enumerable.Range(0, rect.Area).Select(rect.CellAt);
    }
}
