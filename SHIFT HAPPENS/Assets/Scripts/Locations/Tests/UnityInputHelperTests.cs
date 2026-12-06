using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Shapes;

namespace ShiftHappens.Locations.Tests
{
    public class UnityInputHelperTests
    {
        private static readonly CellLayout TwoUnitCells = new CellLayout(0f, 0f, 2f);

        [Test]
        public void Raster_ThinStripBlocksTheCellsItCrosses()
        {
            var strip = new List<Vector2> { new Vector2(7.2f, 0f), new Vector2(7.9f, 0f), new Vector2(7.9f, 8f), new Vector2(7.2f, 8f) };
            var bounds = new CellRect(0, 0, 6, 6);
            bool[] mask = new bool[bounds.Area];

            PolygonRaster.Mark(strip, TwoUnitCells, bounds, mask);

            for (int y = 0; y < 4; y++)
            {
                Assert.IsTrue(mask[bounds.IndexOf(new Cell(3, y))], $"row {y}");
                Assert.IsFalse(mask[bounds.IndexOf(new Cell(4, y))], $"row {y}");
            }
            Assert.IsFalse(mask[bounds.IndexOf(new Cell(3, 4))]);
        }

        [Test]
        public void Raster_EdgeOnlyTouchingACellDoesNotBlockIt()
        {
            var square = new List<Vector2> { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(4f, 4f), new Vector2(0f, 4f) };
            var bounds = new CellRect(0, 0, 4, 4);
            bool[] mask = new bool[bounds.Area];

            PolygonRaster.Mark(square, TwoUnitCells, bounds, mask);

            Assert.IsTrue(mask[bounds.IndexOf(new Cell(1, 1))]);
            Assert.IsFalse(mask[bounds.IndexOf(new Cell(2, 1))]);
            Assert.IsFalse(mask[bounds.IndexOf(new Cell(1, 2))]);
        }

        [Test]
        public void Raster_BigPolygonBlocksCellsFullyInside()
        {
            var big = new List<Vector2> { new Vector2(-10f, -10f), new Vector2(30f, -10f), new Vector2(30f, 30f), new Vector2(-10f, 30f) };

            Assert.IsTrue(PolygonRaster.Overlaps(big, TwoUnitCells, new Cell(3, 3)));
        }

        [Test]
        public void Sealing_NarrowDoorGrowsSidewaysUntilTheWalls()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #.......#
                #.......#
                #.......#
                ##..+..##
                #.......#
                #.......#
                #.......#
                #########");
            var sources = new TextSources(text);

            CellRect sealedArea = DoorSealing.Seal(new CellRect(4, 4, 1, 1), sources.IsWalkable);

            Assert.AreEqual(new CellRect(2, 4, 5, 1), sealedArea);
        }

        [Test]
        public void Sealing_SideDoorGrowsAlongItsWall()
        {
            TextMap text = TextMap.Parse(@"
                ###########
                #....#....#
                #.........#
                #....+....#
                #.........#
                #....#....#
                ###########");
            var sources = new TextSources(text);

            CellRect sealedArea = DoorSealing.Seal(new CellRect(5, 3, 1, 1), sources.IsWalkable);

            Assert.AreEqual(new CellRect(5, 2, 1, 3), sealedArea);
        }

        [Test]
        public void Sealing_DoorThatAlreadyFitsStaysTheSame()
        {
            TextMap text = TextMap.Parse(@"
                #####
                #...#
                ##+##
                #...#
                #####");

            Assert.AreEqual(new CellRect(2, 2, 1, 1), DoorSealing.Seal(new CellRect(2, 2, 1, 1), new TextSources(text).IsWalkable));
        }
    }
}
