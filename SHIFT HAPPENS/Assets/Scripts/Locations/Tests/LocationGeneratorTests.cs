using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;

namespace ShiftHappens.Locations.Tests
{
    public class LocationGeneratorTests
    {
        private const string TwoRoomsAndHallway = @"
            #########
            #a..#b..#
            #...#...#
            ##+###+##
            #h......#
            #########";

        [Test]
        public void Generate_DoorsSplitTheFloorIntoSpaces()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = Generate(text).Map;

            Assert.AreEqual(1, map.FloorCount);
            Assert.AreEqual(3, map.Spaces.Count);
            CollectionAssert.AllItemsAreUnique(new[] { At(map, text, 'a'), At(map, text, 'b'), At(map, text, 'h') });
            Assert.AreEqual(6, map.Get(At(map, text, 'a')).Area);
        }

        [Test]
        public void Generate_DoorBetweenTwoSpacesBecomesAConnection()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap map = Generate(text).Map;
            SpaceId room = At(map, text, 'a');
            SpaceId hallway = At(map, text, 'h');
            Connection door = map.Connections[map.ConnectionsOf(room).Single()];

            Assert.AreEqual(2, map.Connections.Count);
            Assert.AreEqual(ConnectionKind.Door, door.Kind);
            Assert.AreEqual(hallway, door.Other(room));
            Assert.AreEqual(room, map.SpaceAt(door.CellOn(room)));
            Assert.AreEqual(hallway, map.SpaceAt(door.CellOn(hallway)));
            CollectionAssert.Contains(new[] { room, hallway }, map.SpaceAt(text.Find('+')));
            Assert.AreEqual(new FloorId(0), map.FloorAt(text.Find('+')));
        }

        [Test]
        public void Generate_DoorInsideOneSpaceIsIgnoredLikeALocker()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #a....#
                #..+..#
                #######");
            GenerationResult result = Generate(text);

            Assert.AreEqual(1, result.Map.Spaces.Count);
            Assert.IsEmpty(result.Map.Connections);
            Assert.IsFalse(result.HasIssues);
            Assert.AreEqual(At(result.Map, text, 'a'), result.Map.SpaceAt(text.Find('+')));
        }

        [Test]
        public void Generate_DoorCellsAreSplitBetweenBothSides()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #a....#
                ##+####
                ##+####
                #h....#
                #######");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual(map.SpaceAt(text.Find('a')), map.SpaceAt(new Cell(2, 3)));
            Assert.AreEqual(map.SpaceAt(text.Find('h')), map.SpaceAt(new Cell(2, 2)));
            Assert.AreEqual(1, map.Connections.Count);
        }

        [Test]
        public void Generate_WideDoorMakesOneConnection()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #a....#
                ##++###
                #h....#
                #######");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual(2, map.Spaces.Count);
            Assert.AreEqual(1, map.Connections.Count);
        }

        [Test]
        public void Generate_DoorTouchingThreeSpacesIsReported()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #a.+b.#
                ###.###
                #h....#
                #######");
            GenerationResult result = Generate(text);

            Assert.AreEqual(3, result.Map.Spaces.Count);
            Assert.IsEmpty(result.Map.Connections);
            Assert.AreEqual(1, result.Issues.Count);
        }

        [Test]
        public void Generate_FloorsAreOrderedFromTheBottomAndLinkedByStairs()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #u...1#
                #######

                #######
                #d...1#
                #######");
            LocationMap map = Generate(text).Map;
            SpaceId down = At(map, text, 'd');
            SpaceId up = At(map, text, 'u');

            Assert.AreEqual(2, map.FloorCount);
            Assert.AreEqual(new FloorId(0), map.Get(down).Floor);
            Assert.AreEqual(new FloorId(1), map.Get(up).Floor);
            Assert.AreEqual(1, map.Connections.Count);
            Assert.AreEqual(ConnectionKind.Stair, map.Connections[0].Kind);
            Assert.AreEqual(up, map.Connections[0].Other(down));
        }

        [Test]
        public void Generate_StairWithBothEndsInOneSpaceIsReported()
        {
            GenerationResult result = TextSources.Generate(@"
                #######
                #a1..1#
                #######");

            Assert.IsEmpty(result.Map.Connections);
            Assert.AreEqual(1, result.Issues.Count);
        }

        [Test]
        public void Generate_StairEndingOnNonWalkableCellNearHallwayConnectsBothFloors()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #### ####
                #u......#
                #########

                #########
                #### ####
                #### ####
                #d......#
                #########");
            Cell bottomLanding = new Cell(4, 2);
            Cell topLanding = new Cell(4, 7);
            GenerationResult result = new TextSources(text).AddStair(bottomLanding, topLanding).Generate();
            LocationMap map = result.Map;
            SpaceId down = At(map, text, 'd');
            SpaceId up = At(map, text, 'u');

            Assert.IsFalse(result.HasIssues);
            Assert.AreEqual(1, map.Connections.Count);
            Assert.AreEqual(ConnectionKind.Stair, map.Connections[0].Kind);
            Assert.AreEqual(up, map.Connections[0].Other(down));
            Assert.AreEqual(bottomLanding, map.Connections[0].CellOn(down));
            Assert.AreEqual(topLanding, map.Connections[0].CellOn(up));
        }

        [Test]
        public void Generate_StairEndingFarFromAnySpaceIsReported()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #a....#
                #######");
            GenerationResult result = new TextSources(text).AddStair(text.Find('a'), new Cell(20, 20)).Generate();

            Assert.IsEmpty(result.Map.Connections);
            Assert.AreEqual(1, result.Issues.Count);
        }

        [Test]
        public void Generate_TinyPocketsAreDropped()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #a..#.#
                #######");
            LocationMap map = Generate(text, new GenerationSettings(minFloorArea: 2, minSpaceArea: 2)).Map;

            Assert.AreEqual(1, map.FloorCount);
            Assert.AreEqual(1, map.Spaces.Count);
            Assert.AreEqual(SpaceId.None, map.SpaceAt(new Cell(5, 1)));
            Assert.AreEqual(FloorId.None, map.FloorAt(new Cell(5, 1)));
        }

        [Test]
        public void Generate_RunsEveryPassInOrder()
        {
            var order = new List<string>();
            var generator = new LocationGenerator(new RecordingPass("first", order), new RecordingPass("second", order));
            GenerationResult result = new TextSources(TextMap.Parse("#")).Generate(generator);

            CollectionAssert.AreEqual(new[] { "first", "second" }, order);
            Assert.AreEqual(0, result.Map.Spaces.Count);
        }

        [Test]
        public void Stage_RunsItsPassesInOrderInsideThePipeline()
        {
            var order = new List<string>();
            var stage = new GenerationStage("stage", new RecordingPass("a", order), new RecordingPass("b", order));
            var generator = new LocationGenerator(stage, new RecordingPass("after", order));
            new TextSources(TextMap.Parse("#")).Generate(generator);

            CollectionAssert.AreEqual(new[] { "a", "b", "after" }, order);
        }

        [Test]
        public void CreateDefault_IsBuiltFromNamedStages()
        {
            string[] names = LocationGenerator.CreateDefault().Passes.Select(pass => pass.ToString()).ToArray();

            CollectionAssert.AreEqual(new[] { "FindSpaces", "Connect", "PreviewIdentity", "Classify", "Identify", "Name" }, names);
        }

        private static GenerationResult Generate(TextMap text, GenerationSettings settings = null)
        {
            return new TextSources(text).Generate(settings);
        }

        private static SpaceId At(LocationMap map, TextMap text, char marker) => map.SpaceAt(text.Find(marker));

        private sealed class RecordingPass : IGenerationPass
        {
            private readonly string name;
            private readonly List<string> order;

            public RecordingPass(string name, List<string> order)
            {
                this.name = name;
                this.order = order;
            }

            public void Run(GenerationContext context) => order.Add(name);
        }
    }
}
