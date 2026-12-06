using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Tests
{
    public class MergeAndOpenRuleTests
    {
        private const string BathroomWithStalls = @"
            #############
            #T#T#T#a..#b#
            #+#+#+#...#.#
            #.......+.#.#
            #.........#+#
            ####+######.#
            #h..........#
            #############";

        [Test]
        public void Merge_StallsJoinTheRoomTheyOpenOnto()
        {
            TextMap text = TextMap.Parse(BathroomWithStalls);
            LocationMap map = new TextSources(text).Generate(new GenerationSettings(minRoomArea: 3)).Map;
            SpaceId bathroom = map.SpaceAt(new Cell(2, 4));

            Assert.AreEqual(bathroom, map.SpaceAt(new Cell(1, 6)));
            Assert.AreEqual(bathroom, map.SpaceAt(new Cell(5, 6)));
            Assert.AreEqual(bathroom, map.SpaceAt(new Cell(1, 5)));
            Assert.AreEqual(SpaceKind.Closed, map.Get(bathroom).Kind);
            Assert.AreEqual(SpaceKind.Open, map.Get(map.SpaceAt(text.Find('h'))).Kind);
        }

        [Test]
        public void Merge_KeepsSmallSpacesWithMoreThanOneNeighbour()
        {
            LocationMap map = TextSources.Generate(@"
                #########
                #a..+b..#
                #...#...#
                ##+###+##
                #h......#
                #########", new GenerationSettings(minRoomArea: 50)).Map;

            Assert.AreEqual(3, map.Spaces.Count);
        }

        [Test]
        public void Merge_IsOffByDefault()
        {
            TextMap text = TextMap.Parse(BathroomWithStalls);
            LocationMap map = new TextSources(text).Generate().Map;

            Assert.AreNotEqual(map.SpaceAt(new Cell(1, 6)), map.SpaceAt(new Cell(2, 4)));
        }

        [Test]
        public void Merge_LeavesAValidMap()
        {
            TextMap text = TextMap.Parse(BathroomWithStalls);
            LocationMap map = new TextSources(text).Generate(new GenerationSettings(minRoomArea: 3)).Map;

            Assert.IsTrue(map.Connections.All(c => map.Contains(c.A) && map.Contains(c.B)));
            Assert.IsTrue(map.Spaces.All(space => space.Cells.All(cell => map.SpaceAt(cell) == space.Id)));
        }

        [Test]
        public void Floors_ConnectThroughDoorsEvenWhenWallsCoverTheGap()
        {
            var sources = new TextSources(TextMap.Parse(@"
                #######
                #a....#
                ###+###
                #h....#
                #######"));
            var closedGap = new ClosedDoorGap(sources);
            GenerationResult result = LocationGenerator.CreateDefault().Generate(new GenerationInput(closedGap, sources.Connectors));

            Assert.AreEqual(1, result.Map.FloorCount);
            Assert.AreEqual(1, result.Map.Connections.Count);
        }

        [Test]
        public void Floors_TouchingTheEdgeAreOutsideWhenAsked()
        {
            const string map = @"
                .........
                .#######.
                .#a....#.
                .#######.
                .........";

            Assert.AreEqual(2, TextSources.Generate(map).Map.FloorCount);
            Assert.AreEqual(1, TextSources.Generate(map, new GenerationSettings(dropOutsideFloors: true)).Map.FloorCount);
        }

        [Test]
        public void Floors_NextToEmptyOutsideAreDroppedButInnerHolesAreNot()
        {
            const string map = @"
                         
                 ....... 
                 .#####. 
                 .#a..#. 
                 .#. .#. 
                 .#...#. 
                 .#####. 
                 ....... 
                         ";

            LocationMap result = TextSources.Generate(map, new GenerationSettings(dropOutsideFloors: true)).Map;

            Assert.AreEqual(1, result.FloorCount);
            Assert.AreEqual(8, result.Spaces.Single().Area);
        }

        [Test]
        public void Merge_SameTypeRoomsJoinedOnlyToEachOtherBecomeOne()
        {
            var bathroom = new RoomTypeInfo("bathroom", "Bathroom", new Dictionary<string, float> { { "Toilet", 1f }, { "Sink", 1f } });
            var namer = new HintScoreNamer(new[] { bathroom });
            TextMap text = TextMap.Parse(@"
                ###########
                #T..T..T..#
                ##+####+###
                #S........#
                #S........#
                ####+######
                #h........#
                #.........#
                ##+##+##+##
                #a.#b.#c..#
                ###########");
            LocationMap map = new TextSources(text).AddHints('T', "Toilet").AddHints('S', "Sink").Generate(namer: namer).Map;
            SpaceId stalls = map.SpaceAt(new Cell(1, 9));
            SpaceId sinks = map.SpaceAt(new Cell(1, 7));

            Assert.AreEqual(sinks, stalls);
            Assert.AreEqual("Bathroom", map.Get(sinks).Name);
        }

        [Test]
        public void Excluded_CellsAreLeftOutOfEverySpace()
        {
            var sources = new TextSources(TextMap.Parse(@"
                #########
                #a......#
                #########"));
            var masked = new MaskedCellSource(sources, new[] { new CellRect(4, 1, 4, 1) });
            LocationMap map = LocationGenerator.CreateDefault().Generate(new GenerationInput(masked, sources.Connectors)).Map;

            Assert.AreEqual(3, map.Spaces.Single().Area);
            Assert.AreEqual(SpaceId.None, map.SpaceAt(new Cell(6, 1)));
        }

        [Test]
        public void Naming_RoomTypesSkipHallwaysUnlessAllowed()
        {
            var storage = new RoomTypeInfo("storage", "Storage", new Dictionary<string, float> { { "Shelf", 1f } });
            var lounge = new RoomTypeInfo("lounge", "Lounge", new Dictionary<string, float> { { "Couch", 1f } }, appliesToOpen: true);
            var namer = new HintScoreNamer(new[] { storage, lounge });
            var shelves = new Dictionary<string, int> { { "Shelf", 9 } };
            var couches = new Dictionary<string, int> { { "Couch", 2 } };

            Assert.AreEqual("hallway", namer.Choose(new SpaceNameFacts(SpaceKind.Open, 50, shelves)).Id);
            Assert.AreEqual("storage", namer.Choose(new SpaceNameFacts(SpaceKind.Closed, 50, shelves)).Id);
            Assert.AreEqual("lounge", namer.Choose(new SpaceNameFacts(SpaceKind.Open, 50, couches)).Id);
        }

        private sealed class ClosedDoorGap : ICellSource
        {
            private readonly TextSources inner;

            public ClosedDoorGap(TextSources inner) => this.inner = inner;

            public CellLayout Layout => inner.Layout;
            public CellRect Bounds => inner.Bounds;

            public bool IsWalkable(Cell cell) => cell != new Cell(3, 2) && inner.IsWalkable(cell);
            public bool IsVoid(Cell cell) => inner.IsVoid(cell);
        }
    }
}
