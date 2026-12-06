using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Tests
{
    public class IdentityTests
    {
        private const string TwoRoomsAndHallway = @"
            #########
            #a..#b..#
            #...#...#
            ##+###+##
            #h......#
            #########";

        private const string RoomAGrewAndANewRoom = @"
            #############
            #a...#b..#c.#
            #....#...#..#
            ##+####+###+#
            #h..........#
            #############";

        private const string ThreeBathrooms = @"
            #############
            #T..#T..#T..#
            #...#...#...#
            ##+###+###+##
            #h..........#
            #############";

        private static readonly RoomTypeInfo Bathroom =
            new RoomTypeInfo("bathroom", "Bathroom", new Dictionary<string, float> { { "Toilet", 1f } }, "Men's Bathroom", "Women's Bathroom");

        private static readonly RoomTypeInfo Kitchen = new RoomTypeInfo("kitchen", "Kitchen");

        private static readonly ISpaceNamer Namer = new HintScoreNamer(new[] { Bathroom, Kitchen });

        [Test]
        public void Keys_AreTheSameWhenNothingChanged()
        {
            LocationMap first = TextSources.Generate(TwoRoomsAndHallway).Map;
            LocationMap second = new TextSources(TextMap.Parse(TwoRoomsAndHallway)).Generate(previous: IdentitySnapshot.From(first)).Map;

            CollectionAssert.AreEqual(first.Spaces.Select(space => space.Key), second.Spaces.Select(space => space.Key));
            Assert.IsTrue(second.Spaces.All(space => space.Key.IsValid));
        }

        [Test]
        public void Keys_SurviveAMovedWallAndNewRoomsGetFreshKeys()
        {
            TextMap before = TextMap.Parse(TwoRoomsAndHallway);
            TextMap after = TextMap.Parse(RoomAGrewAndANewRoom);
            LocationMap first = new TextSources(before).Generate().Map;
            LocationMap second = new TextSources(after).Generate(previous: IdentitySnapshot.From(first)).Map;

            Assert.AreEqual(KeyAt(first, before.Find('a')), KeyAt(second, after.Find('a')));
            Assert.AreEqual(KeyAt(first, before.Find('h')), KeyAt(second, after.Find('h')));
            Assert.Greater(KeyAt(second, after.Find('c')).Value, first.Spaces.Max(space => space.Key.Value));
            Assert.AreEqual(second.SpaceAt(after.Find('c')), second.FindByKey(KeyAt(second, after.Find('c'))));
        }

        [Test]
        public void Keys_NeverReuseAKeyAnOverrideStillUses()
        {
            var overrides = new OverrideData(new[] { new SpaceOverride(new SpaceKey(50), "Gone Room") });
            GenerationResult result = new TextSources(TextMap.Parse(TwoRoomsAndHallway)).Generate(overrides: overrides);

            Assert.IsTrue(result.Map.Spaces.All(space => space.Key.Value > 50));
            Assert.AreEqual(1, result.Issues.Count);
        }

        [Test]
        public void Override_NameWinsAndLeavesTheOthersToPairUp()
        {
            TextMap text = TextMap.Parse(ThreeBathrooms);
            LocationMap first = Generate(text).Map;
            SpaceKey staffKey = KeyAt(first, new Cell(9, 4));
            var overrides = new OverrideData(new[] { new SpaceOverride(staffKey, "Staff Bathroom") });

            LocationMap map = Generate(text, IdentitySnapshot.From(first), overrides).Map;
            LocationSpace staff = map.Get(map.SpaceAt(new Cell(9, 4)));

            Assert.AreEqual("Bathroom 3", first.Get(first.SpaceAt(new Cell(9, 4))).Name);
            Assert.AreEqual("Staff Bathroom", staff.Name);
            Assert.AreEqual(SpaceLabel.Custom("bathroom"), staff.Label);
            Assert.AreEqual("Men's Bathroom", map.Get(map.SpaceAt(new Cell(1, 4))).Name);
            Assert.AreEqual("Women's Bathroom", map.Get(map.SpaceAt(new Cell(5, 4))).Name);
        }

        [Test]
        public void Override_TypeAndKindReplaceTheGuess()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap first = Generate(text).Map;
            var overrides = new OverrideData(new[]
            {
                new SpaceOverride(KeyAt(first, text.Find('a')), typeId: "kitchen"),
                new SpaceOverride(KeyAt(first, text.Find('b')), kind: SpaceKind.Open)
            });

            LocationMap map = Generate(text, IdentitySnapshot.From(first), overrides).Map;

            Assert.AreEqual("Kitchen", map.Get(map.SpaceAt(text.Find('a'))).Name);
            Assert.AreEqual(SpaceKind.Open, map.Get(map.SpaceAt(text.Find('b'))).Kind);
        }

        [Test]
        public void Override_WithAnUnknownTypeIsReported()
        {
            TextMap text = TextMap.Parse(TwoRoomsAndHallway);
            LocationMap first = Generate(text).Map;
            var overrides = new OverrideData(new[] { new SpaceOverride(KeyAt(first, text.Find('a')), typeId: "spaceship") });

            GenerationResult result = Generate(text, IdentitySnapshot.From(first), overrides);

            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual("room", result.Map.Get(result.Map.SpaceAt(text.Find('a'))).Label.TypeId);
        }

        [Test]
        public void Fingerprint_ChangesOnlyWhenTheInputChanges()
        {
            ulong original = Fingerprint(TwoRoomsAndHallway);

            Assert.AreEqual(original, Fingerprint(TwoRoomsAndHallway));
            Assert.AreNotEqual(original, Fingerprint(TwoRoomsAndHallway.Replace("#a..#", "#a.##")));
            Assert.AreNotEqual(original, Fingerprint(TwoRoomsAndHallway.Replace("##+###+##", "##+######")));
        }

        [Test]
        public void Fingerprint_IgnoresHintOrderButNotHintKeys()
        {
            TextMap text = TextMap.Parse(ThreeBathrooms);
            ulong ab = InputFingerprint.Of(new TextSources(text).AddHints('T', "Toilet").AddHints('h', "Plant").Input());
            ulong ba = InputFingerprint.Of(new TextSources(text).AddHints('h', "Plant").AddHints('T', "Toilet").Input());
            ulong other = InputFingerprint.Of(new TextSources(text).AddHints('T', "Sink").AddHints('h', "Plant").Input());

            Assert.AreEqual(ab, ba);
            Assert.AreNotEqual(ab, other);
        }

        [Test]
        public void Fingerprint_SeesOverridesAndRoomTypes()
        {
            var sources = new TextSources(TextMap.Parse(TwoRoomsAndHallway));
            ulong plain = InputFingerprint.Of(sources.Input());
            ulong withOverride = InputFingerprint.Of(sources.Input(overrides: new OverrideData(new[] { new SpaceOverride(new SpaceKey(0), "Office") })));
            ulong withTypes = InputFingerprint.Of(sources.Input(), new[] { Bathroom });

            Assert.AreNotEqual(plain, withOverride);
            Assert.AreNotEqual(plain, withTypes);
        }

        private static ulong Fingerprint(string map) => InputFingerprint.Of(new TextSources(TextMap.Parse(map)).Input());

        private static SpaceKey KeyAt(LocationMap map, Cell cell) => map.Get(map.SpaceAt(cell)).Key;

        private static GenerationResult Generate(TextMap text, IdentitySnapshot previous = null, OverrideData overrides = null) =>
            new TextSources(text).AddHints('T', "Toilet").Generate(namer: Namer, previous: previous, overrides: overrides);
    }
}
