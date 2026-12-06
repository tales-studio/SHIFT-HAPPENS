using System.Collections.Generic;
using NUnit.Framework;

namespace ShiftHappens.Locations.Tests
{
    public class SpaceTrackingTests
    {
        private const string Building = @"
            #########
            #a......#
            ##+######
            #h.....1#
            #########

            #########
            #u.....1#
            #########";

        [Test]
        public void Walking_ThroughADoorKeepsTheLastSpaceUntilTheOtherSide()
        {
            TextMap text = TextMap.Parse(Building);
            LocationMap map = TextSources.Generate(Building).Map;
            var tracking = new SpaceTracking(map);
            var changes = new List<SpaceChange>();
            tracking.Changed += changes.Add;

            tracking.MoveTo(new Cell(2, 5));
            tracking.MoveTo(new Cell(2, 6));
            SpaceId onDoor = tracking.Space;
            tracking.MoveTo(new Cell(2, 7));

            Assert.AreEqual(map.SpaceAt(text.Find('h')), onDoor);
            Assert.AreEqual(map.SpaceAt(text.Find('a')), tracking.Space);
            Assert.AreEqual(2, changes.Count);
            Assert.IsTrue(changes[0].IsJump);
            Assert.IsFalse(changes[1].IsJump);
            Assert.IsFalse(changes[1].FloorChanged);
        }

        [Test]
        public void Moving_FarInOneStepIsAJumpAndChangesFloor()
        {
            TextMap text = TextMap.Parse(Building);
            LocationMap map = TextSources.Generate(Building).Map;
            var tracking = new SpaceTracking(map, jumpCells: 2);
            SpaceChange last = default;
            tracking.Changed += change => last = change;

            tracking.MoveTo(text.Find('h'));
            tracking.MoveTo(text.Find('u'));

            Assert.AreEqual(map.SpaceAt(text.Find('u')), tracking.Space);
            Assert.IsTrue(last.IsJump);
            Assert.IsTrue(last.FloorChanged);
        }

        [Test]
        public void Landing_OnADoorPicksTheNearestSpace()
        {
            TextMap text = TextMap.Parse(Building);
            LocationMap map = TextSources.Generate(Building).Map;
            var tracking = new SpaceTracking(map);

            tracking.JumpTo(text.Find('+'));

            Assert.IsTrue(tracking.Space.IsValid);
            Assert.AreEqual(map.FloorAt(text.Find('+')), tracking.Floor);
        }

        [Test]
        public void Standing_StillRaisesNothing()
        {
            TextMap text = TextMap.Parse(Building);
            var tracking = new SpaceTracking(TextSources.Generate(Building).Map);
            int count = 0;
            tracking.Changed += _ => count++;

            tracking.MoveTo(text.Find('h'));
            tracking.MoveTo(text.Find('h'));
            tracking.MoveTo(text.Find('h') + Cell.Right);

            Assert.AreEqual(1, count);
        }
    }
}
