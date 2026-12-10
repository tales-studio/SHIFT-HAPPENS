using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Shapes;

namespace ShiftHappens.Locations.Tests
{
    public class SpaceUnitMapTests
    {
        private const string HallwayWithLobby = @"
            #########
            #a..#b..#
            #...#...#
            ##+###+##
            #h..~~~.#
            #...~~~.#
            #########";

        [Test]
        public void Units_OpenSpacesFollowTheirParent()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            LocationMap map = TextSources.Generate(HallwayWithLobby).Map;
            var units = new SpaceUnitMap<List<Cell>>(map, (owner, cells) => cells.ToList());

            Assert.AreEqual(3, units.Units.Count);
            Assert.AreSame(units.For(map.SpaceAt(text.Find('h'))), units.For(map.SpaceAt(text.Find('~'))));
            Assert.AreNotSame(units.For(map.SpaceAt(text.Find('a'))), units.For(map.SpaceAt(text.Find('h'))));
            Assert.AreEqual(16, units.For(map.SpaceAt(text.Find('h'))).Count);
        }

        [Test]
        public void Units_CanKeepOpenSpacesSeparate()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            LocationMap map = TextSources.Generate(HallwayWithLobby).Map;
            var units = new SpaceUnitMap<List<Cell>>(map, (owner, cells) => cells.ToList(), followParent: false);

            Assert.AreEqual(4, units.Units.Count);
            Assert.AreNotSame(units.For(map.SpaceAt(text.Find('h'))), units.For(map.SpaceAt(text.Find('~'))));
        }

        [Test]
        public void Select_KeepsTheSameOwners()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            LocationMap map = TextSources.Generate(HallwayWithLobby).Map;
            var units = new SpaceUnitMap<List<Cell>>(map, (owner, cells) => cells.ToList());
            SpaceUnitMap<string> counts = units.Select((owner, cells) => cells.Count.ToString());

            Assert.AreEqual("16", counts.For(map.SpaceAt(text.Find('~'))));
            CollectionAssert.AreEquivalent(units.Owners, counts.Owners);
        }

        [Test]
        public void Units_IncludeTheWallsAndDoorsTheyOwn()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            LocationMap map = TextSources.Generate(HallwayWithLobby).Map;
            var units = new SpaceUnitMap<List<Cell>>(map, (owner, cells) => cells.ToList(), boundaries: new SouthWallOwnership());
            List<Cell> hallway = units.For(map.SpaceAt(text.Find('h')));
            List<Cell> room = units.For(map.SpaceAt(text.Find('a')));

            CollectionAssert.Contains(hallway, text.Find('+'));
            CollectionAssert.Contains(hallway, new Cell(1, 3));
            CollectionAssert.Contains(room, new Cell(1, 6));
            Assert.IsNull(units.For(SpaceId.None));
        }

        [Test]
        public void Units_SeparatePartsSplitsRoomPartsWhileKeepingLobbyMerged()
        {
            const string suite = @"
                ###############
                #h.....~~~....#
                ##+############
                #c..#BBBBBBBBB#
                #...#.........#
                #...#.........#
                #.............#
                ###.#####.#####
                #DDD.....DDD..#
                #.............#
                #.............#
                ###############";
            TextMap text = TextMap.Parse(suite);
            var namer = new Naming.HintScoreNamer(new[]
            {
                new Naming.RoomTypeInfo("bedroom", "Bedroom", new Dictionary<string, float> { { "Bed", 1f } }),
                new Naming.RoomTypeInfo("study_area", "Study Area", new Dictionary<string, float> { { "Desk", 1f } }, appliesToOpen: true)
            });
            LocationMap map = new TextSources(text).AddHints('B', "Bed").AddHints('D', "Desk").Generate(
                new GenerationSettings(minRoomArea: 8, subAreaOpeningWidth: 2),
                namer).Map;

            var units = new SpaceUnitMap<List<Cell>>(map, (owner, cells) => cells.ToList(), separateParts: true);

            Assert.AreEqual(4, units.Units.Count);
            Assert.AreSame(units.For(map.SpaceAt(text.Find('h'))), units.For(map.SpaceAt(text.Find('~'))));
            Assert.AreNotSame(units.For(map.SpaceAt(text.Find('B'))), units.For(map.SpaceAt(text.Find('D'))));
            Assert.AreNotSame(units.For(map.SpaceAt(text.Find('B'))), units.For(map.SpaceAt(text.Find('c'))));
            Assert.AreNotSame(units.For(map.SpaceAt(text.Find('D'))), units.For(map.SpaceAt(text.Find('c'))));
        }
    }
}
