using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Baking;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Shapes;

namespace ShiftHappens.Locations.Tests
{
    public class RoomOutlineTests
    {
        private const string Room = @"
            #########
            #########
            #a......#
            #.......#
            #########";

        [Test]
        public void Outline_FollowsTheInnerFacesAndTheTopOfTheNorthWall()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.AreEqual(1f, outline.XMin, 0.1f);
            Assert.AreEqual(8f, outline.XMax, 0.1f);
            Assert.AreEqual(1f, outline.YMin, 0.1f);
            Assert.AreEqual(4f, outline.YMax, 0.15f);
        }

        [Test]
        public void Generator_StoresOutlinesWhenGivenAMeasurer()
        {
            TextMap text = TextMap.Parse(Room);
            var sources = new TextSources(text);
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y));

            LocationMap map = LocationGenerator.CreateDefault().Generate(sources.Input(), outlines).Map;

            Assert.IsTrue(map.TryGetOutline(map.SpaceAt(text.Find('a')), out WorldRect outline));
            Assert.AreEqual(1f, outline.XMin, 0.1f);
            Assert.AreEqual(1, BakedMap.From(map).ToMap().Outlines.Count);
        }

        [Test]
        public void Outline_ReachesWallsThatStartInsideACell()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) => x < 0.6f || x > 8.4f || y < 0.7f || y > 3f);

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.AreEqual(0.6f, outline.XMin, 0.06f);
            Assert.AreEqual(8.4f, outline.XMax, 0.06f);
            Assert.AreEqual(0.7f, outline.YMin, 0.06f);
        }

        [Test]
        public void Outline_StopsWhereWallArtThatOverlapsTheRoomEnds()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) => x < 1.4f || x > 7.7f || y < 1.5f || y > 3f);

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.AreEqual(1.4f, outline.XMin, 0.06f);
            Assert.AreEqual(7.7f, outline.XMax, 0.06f);
            Assert.AreEqual(1.5f, outline.YMin, 0.06f);
        }

        [Test]
        public void Core_IgnoresDoorBumpsThatStickOutOfTheRoom()
        {
            var cells = new List<Cell>();
            for (int y = 0; y < 6; y++)
            {
                for (int x = 0; x < 10; x++) cells.Add(new Cell(x, y));
            }
            cells.Add(new Cell(4, -1));
            cells.Add(new Cell(5, -1));
            cells.Add(new Cell(4, -2));
            cells.Add(new Cell(5, -2));

            Assert.AreEqual(new CellRect(0, 0, 10, 6), RoomOutlines.CoreOf(cells));
        }

        [Test]
        public void Subtract_LeavesOnlyTheUncoveredParts()
        {
            List<WorldRect> pieces = WorldRect.Subtract(new WorldRect(0f, 0f, 10f, 10f), new[] { new WorldRect(2f, 2f, 4f, 4f) });

            Assert.AreEqual(100f - 4f, pieces.Sum(piece => piece.Width * piece.Height), 0.001f);
            Assert.IsFalse(pieces.Any(piece => piece.Overlaps(new WorldRect(2f, 2f, 4f, 4f))));
        }

        private static bool IsWall(TextMap text, float x, float y) => text.At(new Cell((int)System.Math.Floor(x), (int)System.Math.Floor(y))) == '#';
    }
}
