using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Generation.Passes;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Tests
{
    public class OpenSpaceAndClassifyTests
    {
        private const string HallwayWithLobby = @"
            #########
            #a..#b..#
            #...#...#
            ##+###+##
            #h..~~~.#
            #...~~~.#
            #########";

        private const string TwoRoomsAndHallway = @"
            #########
            #a..#b..#
            #...#...#
            ##+###+##
            #h......#
            #########";

        [Test]
        public void OpenSpace_IsCarvedOutOfTheSpaceItSitsIn()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            GenerationResult result = new TextSources(text).Generate();
            LocationMap map = result.Map;
            SpaceId hallway = At(map, text, 'h');
            SpaceId lobby = At(map, text, '~');
            LocationSpace lobbySpace = map.Get(lobby);

            Assert.IsFalse(result.HasIssues);
            Assert.AreEqual(4, map.Spaces.Count);
            Assert.AreNotEqual(hallway, lobby);
            Assert.AreEqual(SpaceKind.Open, lobbySpace.Kind);
            Assert.AreEqual(hallway, lobbySpace.Parent);
            Assert.AreEqual(hallway, map.RootOf(lobby));
            Assert.AreEqual("Open 0", lobbySpace.Name);
            Assert.AreEqual(7, lobbySpace.Area);
            Assert.AreEqual(9, map.Get(hallway).Area);
        }

        [Test]
        public void OpenSpace_TakesOverDoorsThatOpenIntoIt()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            LocationMap map = new TextSources(text).Generate().Map;
            SpaceId roomB = At(map, text, 'b');
            SpaceId hallway = At(map, text, 'h');
            SpaceId lobby = At(map, text, '~');

            Connection door = map.Connections[map.ConnectionsOf(roomB).Single()];
            Connection opening = map.Connections.Single(connection => connection.Kind == ConnectionKind.Opening);

            Assert.AreEqual(lobby, door.Other(roomB));
            CollectionAssert.Contains(new[] { roomB, lobby }, map.SpaceAt(new Cell(6, 3)));
            Assert.AreEqual(hallway, opening.Other(lobby));
            Assert.AreEqual(lobby, map.SpaceAt(opening.CellOn(lobby)));
            Assert.AreEqual(hallway, map.SpaceAt(opening.CellOn(hallway)));
        }

        [Test]
        public void OpenSpace_NestedAreaFindsTheOpenSpaceAroundIt()
        {
            TextMap text = TextMap.Parse(@"
                ##########
                #h.......#
                #........#
                #........#
                ##########");
            var sources = new TextSources(text)
                .AddOpenSpace(new CellRect(4, 2, 1, 1), "Desk")
                .AddOpenSpace(new CellRect(3, 1, 4, 3), "Lobby");
            LocationMap map = sources.Generate().Map;
            SpaceId hallway = At(map, text, 'h');
            SpaceId lobby = map.SpaceAt(new Cell(3, 1));
            SpaceId desk = map.SpaceAt(new Cell(4, 2));

            Assert.AreEqual("Lobby", map.Get(lobby).Name);
            Assert.AreEqual("Desk", map.Get(desk).Name);
            Assert.AreEqual(lobby, map.Get(desk).Parent);
            Assert.AreEqual(hallway, map.RootOf(desk));
        }

        [Test]
        public void OpenSpace_CrossingAWallKeepsTheBiggestOwnerAndIsReported()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            var sources = new TextSources(text).AddOpenSpace(new CellRect(1, 1, 5, 3), "Lobby");
            GenerationResult result = sources.Generate();
            SpaceId lobby = result.Map.SpaceAt(new Cell(1, 1));

            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(result.Map.SpaceAt(new Cell(7, 1)), result.Map.Get(lobby).Parent);
            Assert.AreNotEqual(lobby, result.Map.SpaceAt(new Cell(7, 1)));
            Assert.AreEqual(At(result.Map, text, 'a'), result.Map.SpaceAt(new Cell(1, 3)));
        }

        [Test]
        public void OpenSpace_OverNothingIsReported()
        {
            var sources = new TextSources(TextMap.Parse(TwoRoomsAndHallway)).AddOpenSpace(new CellRect(40, 40, 2, 2), "Lost");
            GenerationResult result = sources.Generate();

            Assert.AreEqual(3, result.Map.Spaces.Count);
            Assert.AreEqual(1, result.Issues.Count);
        }

        [Test]
        public void Classify_SpaceWithTheMostDoorsIsTheHallway()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = new TextSources(text).Generate().Map;

            Assert.AreEqual(SpaceKind.Open, map.Get(At(map, text, 'h')).Kind);
            Assert.AreEqual(SpaceKind.Closed, map.Get(At(map, text, 'a')).Kind);
            Assert.AreEqual(SpaceKind.Closed, map.Get(At(map, text, 'b')).Kind);
        }

        [Test]
        public void Classify_DoorsIntoAnOpenSpaceCountForItsParent()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            LocationMap map = new TextSources(text).Generate().Map;

            Assert.AreEqual(SpaceKind.Open, map.Get(At(map, text, 'h')).Kind);
            Assert.AreEqual(SpaceKind.Closed, map.Get(At(map, text, 'a')).Kind);
        }

        [Test]
        public void Classify_SpaceWithStairsIsTheHallway()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #u...1#
                #######

                #######
                #d...1#
                #######");
            LocationMap map = new TextSources(text).Generate().Map;

            Assert.AreEqual(SpaceKind.Open, map.Get(At(map, text, 'u')).Kind);
            Assert.AreEqual(SpaceKind.Open, map.Get(At(map, text, 'd')).Kind);
        }

        [Test]
        public void Classify_UsesTheClassifierItIsGivenButKeepsAuthoredSpacesOpen()
        {
            TextMap text = TextMap.Parse(HallwayWithLobby);
            var generator = new LocationGenerator(
                new SplitFloorsPass(),
                new SplitSpacesPass(),
                new FindConnectionsPass(),
                new AddOpenSpacesPass(),
                new ClassifyPass(new AlwaysClosed()));
            LocationMap map = new TextSources(text).Generate(generator).Map;

            Assert.AreEqual(SpaceKind.Closed, map.Get(At(map, text, 'h')).Kind);
            Assert.AreEqual(SpaceKind.Open, map.Get(At(map, text, '~')).Kind);
        }

        [Test]
        public void OpenSpace_FollowsParentNameWhenMarkedAsPart()
        {
            var bedroom = new RoomTypeInfo("bedroom", "Bedroom", new Dictionary<string, float> { { "Bed", 1f } });
            var namer = new HintScoreNamer(new[] { bedroom });
            TextMap text = TextMap.Parse(@"
                ############
                #B.........#
                ###+########
                #h.........#
                #.........1#
                ############

                ############
                #u........1#
                ############");
            LocationMap map = new TextSources(text)
                .AddHints('B', "Bed")
                .AddOpenSpace(new CellRect(5, 8, 6, 1), "Hallway", followsParentName: true)
                .Generate(namer: namer).Map;
            LocationSpace part = map.Get(map.SpaceAt(new Cell(7, 8)));

            Assert.AreEqual("Bedroom Hallway", part.Name);
            Assert.IsTrue(part.IsPart);
            Assert.AreEqual(map.SpaceAt(text.Find('B')), part.Parent);
        }

        private static SpaceId At(LocationMap map, TextMap text, char marker) => map.SpaceAt(text.Find(marker));

        private sealed class AlwaysClosed : ISpaceClassifier
        {
            public SpaceKind Classify(SpaceFacts facts) => SpaceKind.Closed;
        }
    }
}
