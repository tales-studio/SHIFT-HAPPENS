using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Identity;
using ShiftHappens.Locations.Naming;

namespace ShiftHappens.Locations.Tests
{
    public class SubAreaTests
    {
        private const string Suite = @"
            ###############
            #r............#
            ##########+####
            #h............#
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

        private static readonly ISpaceNamer Namer = new HintScoreNamer(new[]
        {
            new RoomTypeInfo("bedroom", "Bedroom", new Dictionary<string, float> { { "Bed", 1f } }),
            new RoomTypeInfo("study_area", "Study Area", new Dictionary<string, float> { { "Desk", 1f } }, appliesToOpen: true)
        });

        private static readonly GenerationSettings SplitSettings = new GenerationSettings(minRoomArea: 8, subAreaOpeningWidth: 2);

        [Test]
        public void SubAreas_SplitAtNarrowOpeningsAndKeepTheBedsAsTheRoom()
        {
            TextMap text = TextMap.Parse(Suite);
            LocationMap map = Generate(text).Map;
            LocationSpace bedroom = map.Get(map.SpaceAt(text.Find('B')));
            LocationSpace study = map.Get(map.SpaceAt(text.Find('D')));
            LocationSpace corridor = map.Get(map.SpaceAt(text.Find('c')));

            Assert.AreEqual("Bedroom", bedroom.Name);
            Assert.AreEqual(SpaceKind.Closed, bedroom.Kind);
            Assert.AreEqual("Bedroom Study Area", study.Name);
            Assert.AreEqual("Bedroom Hallway", corridor.Name);
            Assert.IsTrue(study.IsPart && corridor.IsPart);
            Assert.IsFalse(map.IsHallway(corridor.Id));
            Assert.IsFalse(map.IsHallway(study.Id));
            Assert.AreEqual(bedroom.Id, study.Parent);
            Assert.AreEqual(bedroom.Id, map.RootOf(corridor.Id));
        }

        [Test]
        public void SubAreas_LeaveRoomsWithWideOpeningsWhole()
        {
            TextMap text = TextMap.Parse(@"
                #############
                #h..........#
                ####+########
                #B..........#
                #...........#
                #####....####
                #D..........#
                #...........#
                #############");
            LocationMap map = Generate(text).Map;

            Assert.AreEqual(map.SpaceAt(text.Find('B')), map.SpaceAt(text.Find('D')));
        }

        [Test]
        public void SubAreas_TakeOverTheirDoorsAndGetOpenings()
        {
            TextMap text = TextMap.Parse(Suite);
            LocationMap map = Generate(text).Map;
            SpaceId corridor = map.SpaceAt(text.Find('c'));
            SpaceId study = map.SpaceAt(text.Find('D'));
            SpaceId hallway = map.SpaceAt(text.Find('h'));

            Assert.IsTrue(map.ConnectionsOf(corridor).Select(i => map.Connections[i]).Any(c => c.Kind == ConnectionKind.Door && c.Other(corridor) == hallway));
            Assert.IsTrue(map.ConnectionsOf(study).Select(i => map.Connections[i]).Any(c => c.Kind == ConnectionKind.Opening));
        }

        [Test]
        public void SubAreas_KeepTheirKeysOnRebake()
        {
            TextMap text = TextMap.Parse(Suite);
            LocationMap first = Generate(text).Map;
            LocationMap second = Generate(text, IdentitySnapshot.From(first)).Map;

            foreach (char marker in new[] { 'B', 'D', 'c', 'h', 'r' })
            {
                Assert.AreEqual(first.Get(first.SpaceAt(text.Find(marker))).Key, second.Get(second.SpaceAt(text.Find(marker))).Key, marker.ToString());
            }
        }

        [Test]
        public void SubAreas_AreOffByDefault()
        {
            TextMap text = TextMap.Parse(Suite);
            LocationMap map = new TextSources(text).AddHints('B', "Bed").AddHints('D', "Desk").Generate(namer: Namer).Map;

            Assert.AreEqual(map.SpaceAt(text.Find('B')), map.SpaceAt(text.Find('D')));
        }

        private static GenerationResult Generate(TextMap text, IdentitySnapshot previous = null) =>
            new TextSources(text).AddHints('B', "Bed").AddHints('D', "Desk").Generate(SplitSettings, Namer, previous);
    }
}
