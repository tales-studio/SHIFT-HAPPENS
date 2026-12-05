using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Tests
{
    public class NamingTests
    {
        private static readonly RoomTypeInfo Kitchen =
            new RoomTypeInfo("kitchen", "Kitchen", new Dictionary<string, float> { { "Microwave", 1f } });

        private static readonly RoomTypeInfo Bathroom =
            new RoomTypeInfo("bathroom", "Bathroom", new Dictionary<string, float> { { "Toilet", 1f } }, "Men's Bathroom", "Women's Bathroom");

        private static readonly RoomTypeInfo Bedroom =
            new RoomTypeInfo("bedroom", "Bedroom", new Dictionary<string, float> { { "Bed", 1f } });

        private static readonly ISpaceNamer Namer = new HintScoreNamer(new[] { Kitchen, Bathroom, Bedroom });

        [Test]
        public void Name_RoomFullOfMicrowavesIsTheKitchen()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #MM.#a..#
                #...#...#
                ##+###+##
                #h......#
                #########");
            LocationMap map = Generate(text).Map;
            LocationSpace kitchen = map.Get(map.SpaceAt(text.Find('M')));

            Assert.AreEqual("Kitchen", kitchen.Name);
            Assert.AreEqual(SpaceLabel.Plain("kitchen"), kitchen.Label);
            Assert.AreEqual("Hallway", map.Get(map.SpaceAt(text.Find('h'))).Name);
        }

        [Test]
        public void Name_HighestScoreWins()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #MTT#a..#
                #...#...#
                ##+###+##
                #h......#
                #########");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual("Bathroom", map.Get(map.SpaceAt(text.Find('M'))).Name);
        }

        [Test]
        public void Name_RoomWithoutHintsGetsTheFallback()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #a..#B..#
                ##+###+##
                #h......#
                #########");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual("Room", map.Get(map.SpaceAt(text.Find('a'))).Name);
        }

        [Test]
        public void Name_TwoBathroomsAreMenOnTheLeftAndWomenOnTheRight()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #T..#T..#
                #...#...#
                ##+###+##
                #h......#
                #########");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual("Men's Bathroom", map.Get(map.SpaceAt(new Cell(1, 4))).Name);
            Assert.AreEqual("Women's Bathroom", map.Get(map.SpaceAt(new Cell(5, 4))).Name);
            Assert.AreEqual(SpaceLabelStyle.Left, map.Get(map.SpaceAt(new Cell(1, 4))).Label.Style);
        }

        [Test]
        public void Name_MoreThanTwoAreNumberedLeftToRightThenTopToBottom()
        {
            TextMap text = TextMap.Parse(@"
                #############
                #T..#T..#B..#
                #...#...#...#
                ##+###+###+##
                #h..........#
                ##+##########
                #T..#
                #...#
                #####");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual("Bathroom 1", map.Get(map.SpaceAt(new Cell(1, 7))).Name);
            Assert.AreEqual("Bathroom 2", map.Get(map.SpaceAt(new Cell(5, 7))).Name);
            Assert.AreEqual("Bathroom 3", map.Get(map.SpaceAt(new Cell(1, 2))).Name);
            Assert.AreEqual("Bedroom", map.Get(map.SpaceAt(new Cell(9, 7))).Name);
            Assert.AreEqual(SpaceLabel.Numbered("bathroom", 3), map.Get(map.SpaceAt(new Cell(1, 2))).Label);
        }

        [Test]
        public void Name_NumbersStartAgainOnEveryFloor()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #B..#B..#
                ##+###+##
                #h.....1#
                #########

                #########
                #B..#B..#
                ##+###+##
                #h.....1#
                #########");
            LocationMap map = Generate(text).Map;
            var names = map.Spaces.Where(space => space.Label.TypeId == "bedroom")
                .Select(space => (space.Floor.Value, space.Name))
                .OrderBy(pair => pair)
                .ToArray();

            CollectionAssert.AreEqual(new[] { (0, "Bedroom 1"), (0, "Bedroom 2"), (1, "Bedroom 1"), (1, "Bedroom 2") }, names);
        }

        [Test]
        public void Name_DrawnOpenSpacesKeepTheirOwnName()
        {
            TextMap text = TextMap.Parse(@"
                #########
                #a..#b..#
                ##+###+##
                #h.~~...#
                #########");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual("Open 0", map.Get(map.SpaceAt(text.Find('~'))).Name);
            Assert.AreEqual("Hallway", map.Get(map.SpaceAt(text.Find('h'))).Name);
        }

        [Test]
        public void Name_HintsNoRoomTypeUsesAreReported()
        {
            TextMap text = TextMap.Parse(@"
                #######
                #MX...#
                #######");
            GenerationResult result = new TextSources(text)
                .AddHints('M', "Microwave")
                .AddHints('X', "Plant")
                .Generate(namer: Namer);

            Assert.AreEqual(1, result.Issues.Count);
            StringAssert.Contains("Plant", result.Issues[0].Message);
        }

        [Test]
        public void ReadingOrder_GoesByRowsFromTheTop()
        {
            var rooms = new[]
            {
                new CellRect(10, 0, 3, 3),
                new CellRect(0, 0, 3, 3),
                new CellRect(5, 10, 3, 3),
                new CellRect(0, 10, 3, 3)
            };

            CollectionAssert.AreEqual(new[] { 3, 2, 1, 0 }, SpaceNumbering.ReadingOrder(rooms));
        }

        private static GenerationResult Generate(TextMap text) =>
            new TextSources(text)
                .AddHints('M', "Microwave")
                .AddHints('T', "Toilet")
                .AddHints('B', "Bed")
                .Generate(namer: Namer);
    }
}
