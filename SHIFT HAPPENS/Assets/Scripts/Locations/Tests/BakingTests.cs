using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Baking;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;

namespace ShiftHappens.Locations.Tests
{
    public class BakingTests
    {
        private const string HallwayWithLobbyAndStairs = @"
            #########
            #a..#b..#
            #...#...#
            ##+###+##
            #h..~~~1#
            #...~~~.#
            #########

            #########
            #u.....1#
            #########";

        [Test]
        public void RunLength_RoundTrips()
        {
            int[] values = { -1, -1, -1, 0, 0, 2, -1, -1 };

            int[] runs = RunLength.Encode(values);

            Assert.AreEqual(8, runs.Length);
            CollectionAssert.AreEqual(values, RunLength.Decode(runs, values.Length));
            CollectionAssert.IsEmpty(RunLength.Encode(new int[0]));
        }

        [Test]
        public void BakedMap_RebuildsTheSameMap()
        {
            var sources = new TextSources(TextMap.Parse(HallwayWithLobbyAndStairs), new CellLayout(-50f, 20f, 2f));
            GenerationResult result = sources.Generate();
            LocationMap original = result.Map;

            LocationMap rebuilt = BakedMap.From(result).ToMap();

            Assert.AreEqual(original.FloorCount, rebuilt.FloorCount);
            Assert.AreEqual(original.Bounds, rebuilt.Bounds);
            Assert.AreEqual(original.Layout.CellSize, rebuilt.Layout.CellSize);
            Assert.AreEqual(original.Spaces.Count, rebuilt.Spaces.Count);
            for (int i = 0; i < original.Spaces.Count; i++)
            {
                LocationSpace a = original.Spaces[i];
                LocationSpace b = rebuilt.Spaces[i];
                Assert.AreEqual((a.Floor, a.Kind, a.Parent, a.Name, a.Key, a.Label), (b.Floor, b.Kind, b.Parent, b.Name, b.Key, b.Label));
                CollectionAssert.AreEquivalent(a.Cells, b.Cells);
            }
            CollectionAssert.AreEqual(original.Connections, rebuilt.Connections);
            for (int index = 0; index < original.Bounds.Area; index++)
            {
                Cell cell = original.Bounds.CellAt(index);
                Assert.AreEqual(original.FloorAt(cell), rebuilt.FloorAt(cell));
            }
        }

        [Test]
        public void BakedMap_KeepsIssuesAsText()
        {
            GenerationResult result = TextSources.Generate(@"
                #######
                #a1..1#
                #######");

            BakedMap baked = BakedMap.From(result);

            Assert.AreEqual(1, baked.issues.Length);
            StringAssert.Contains("Stair", baked.issues[0].message);
            Assert.AreEqual(result.Issues[0].Cell, baked.issues[0].Cell);
        }

        [Test]
        public void BakedOverride_TurnsIntoAnOverrideOnlyWhenItChangesSomething()
        {
            var empty = new BakedOverride { key = 3, generatedName = "Bathroom 3" };
            var renamed = new BakedOverride { key = 3, name = "Staff Bathroom" };
            var kind = new BakedOverride { key = 4, overrideKind = true, kind = SpaceKind.Open };

            Assert.IsTrue(empty.IsEmpty);
            Assert.AreEqual("Staff Bathroom", renamed.ToOverride().Name);
            Assert.IsFalse(renamed.ToOverride().HasKind);
            Assert.AreEqual(SpaceKind.Open, kind.ToOverride().Kind);
        }

        [Test]
        public void Rebake_FromABakedSnapshotKeepsKeys()
        {
            var sources = new TextSources(TextMap.Parse(HallwayWithLobbyAndStairs));
            GenerationResult first = sources.Generate();
            LocationMap stored = BakedMap.From(first).ToMap();

            LocationMap second = sources.Generate(previous: IdentitySnapshot.From(stored)).Map;

            CollectionAssert.AreEqual(first.Map.Spaces.Select(space => space.Key), second.Spaces.Select(space => space.Key));
        }

        [Test]
        public void BakedMap_PreservesConnectionSourceIds()
        {
            var sources = new TextSources(TextMap.Parse(@"
                #######
                #a....#
                ###+###
                #h....#
                #######"));
            Connector original = sources.Connectors[0];
            var connectors = new[] { Connector.Door(original.Area, "door-guid-1") };
            GenerationResult result = LocationGenerator.CreateDefault().Generate(new GenerationInput(sources, connectors));

            LocationMap rebuilt = BakedMap.From(result).ToMap();

            Assert.AreEqual("door-guid-1", rebuilt.Connections[0].SourceId);
        }
    }
}
