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

        private const string LRoom = @"
            #####....
            #####....
            #a..#####
            #.......#
            #.......#
            #########";

        private const string WindowRoom = @"
            #########
            #########
            #a......#
            #.......#
            #########";

        private const string TallRoom = @"
            #########
            #########
            #a......#
            #.......#
            #.......#
            #.......#
            #.......#
            #.......#
            #########";

        private const string DoorBumpRoom = @"
            #########
            #a......#
            #.......#
            ###+#####
            #h......#
            #########";

        [Test]
        public void Outline_FollowsTheInnerFacesAndTheTopOfTheNorthWall()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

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

            Assert.IsTrue(map.TryGetOutlines(map.SpaceAt(text.Find('a')), out IReadOnlyList<WorldRect> stored));
            Assert.AreEqual(1f, stored.Single().XMin, 0.1f);
            Assert.AreEqual(1, BakedMap.From(map).ToMap().Outlines.Count);
        }

        [Test]
        public void Outline_ReachesWallsThatStartInsideACell()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) => x < 0.6f || x > 8.4f || y < 0.7f || y > 3f);

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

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

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(1.4f, outline.XMin, 0.06f);
            Assert.AreEqual(7.7f, outline.XMax, 0.06f);
            Assert.AreEqual(1.5f, outline.YMin, 0.06f);
        }

        [Test]
        public void Outline_CoversNonRectangularRoomAlcovesWithoutOverlappingPieces()
        {
            TextMap text = TextMap.Parse(LRoom);
            LocationMap map = TextSources.Generate(LRoom).Map;
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y));
            LocationSpace room = map.Get(map.SpaceAt(text.Find('a')));

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, room.Id);

            Assert.GreaterOrEqual(rects.Count, 2);
            foreach (Cell cell in room.Cells)
            {
                Assert.IsTrue(rects.Any(rect => rect.Contains(cell.X + 0.5f, cell.Y + 0.5f)), $"Missing cell {cell}");
            }
            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++) Assert.IsFalse(rects[i].Overlaps(rects[j]));
            }
        }

        [Test]
        public void Outline_ClimbsWindowNorthWallsUsingWallColliderWhenArtIsTransparent()
        {
            TextMap text = TextMap.Parse(WindowRoom);
            LocationMap map = TextSources.Generate(WindowRoom).Map;
            var outlines = new RoomOutlines(
                (x, y) => IsWall(text, x, y),
                (x, y) => IsWall(text, x, y) && !(y >= 3.2f && y <= 4.8f && x >= 2f && x <= 7f));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(4f, outline.YMax, 0.15f);
        }

        [Test]
        public void Outline_DoesNotShrinkWholeWallWhenSingleSampleHitsInteriorObstacle()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y) || (y >= 1.8f && y <= 2.2f && x <= 2.4f));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(1f, outline.XMin, 0.1f);
        }

        [Test]
        public void Outline_DoesNotCutTabsAtDoorways()
        {
            TextMap text = TextMap.Parse(DoorBumpRoom);
            LocationMap map = TextSources.Generate(DoorBumpRoom).Map;
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(1f, outline.XMin, 0.1f);
            Assert.AreEqual(8f, outline.XMax, 0.1f);
            Assert.AreEqual(3f, outline.YMin, 0.1f);
        }

        [Test]
        public void Outline_RetreatsOutOfFourUnitSouthWallOverhang()
        {
            TextMap text = TextMap.Parse(TallRoom);
            LocationMap map = TextSources.Generate(TallRoom).Map;
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y) || (y >= 0.5f && y <= 5f));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(5f, outline.YMin, 0.1f);
        }

        [Test]
        public void Outline_IgnoresDeepInteriorSideStallsBeyondOneUnit()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y) || (x <= 2.5f && y >= 1f && y <= 3f));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(1f, outline.XMin, 0.1f);
        }

        [Test]
        public void Outline_HalvesSharedDoubleSideWallForNorthBorder()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines((x, y) =>
                IsWall(text, x, y) ||
                (x >= -1f && x < 1f && y >= 0f && y < 6f) ||
                (x >= 8f && x < 10f && y >= 0f && y < 6f) ||
                (y >= 4f && y < 6f && x >= 0f && x < 9f));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(5f, outline.YMax, 0.1f);
        }

        [Test]
        public void Outline_CoalescesMultiPieceUnionIntoSingleRectangle()
        {
            const string furnished =
                "###########\n" +
                "#.........#\n" +
                "#.##...##.#\n" +
                "#....a....#\n" +
                "#..##.##..#\n" +
                "#.........#\n" +
                "###########";
            TextMap text = TextMap.Parse(furnished);
            LocationMap map = TextSources.Generate(furnished).Map;
            var outlines = new RoomOutlines((x, y) =>
                x >= 0f && x < 11f && y >= 0f && y < 7f &&
                (x < 1f || x >= 10f || y < 1f || y >= 6f));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(1f, outline.XMin, 0.1f);
            Assert.AreEqual(10f, outline.XMax, 0.1f);
            Assert.AreEqual(1f, outline.YMin, 0.1f);
            Assert.AreEqual(6f, outline.YMax, 0.1f);
        }

        [Test]
        public void Generator_StoresOutlinesForClosedAndOpenSpacesWithoutOverlap()
        {
            TextMap text = TextMap.Parse(DoorBumpRoom);
            LocationMap map = LocationGenerator.CreateDefault().Generate(new TextSources(text).Input(), new RoomOutlines((x, y) => IsWall(text, x, y))).Map;

            Assert.IsTrue(map.TryGetOutlines(map.SpaceAt(text.Find('a')), out IReadOnlyList<WorldRect> room));
            Assert.IsTrue(map.TryGetOutlines(map.SpaceAt(text.Find('h')), out IReadOnlyList<WorldRect> hallway));
            Assert.IsFalse(hallway.Any(h => room.Any(r => r.Overlaps(h))));
        }

        [Test]
        public void Outline_DoesNotCarveSouthNotchesAcrossInteriorHorizontalWalls()
        {
            const string stepped =
                "#############\n" +
                "##.........##\n" +
                "#...........#\n" +
                "##....a....##\n" +
                "#############";
            TextMap text = TextMap.Parse(stepped);
            LocationMap map = TextSources.Generate(stepped).Map;
            var outlines = new RoomOutlines((x, y) =>
                x >= 0.2f && x < 12.8f && y >= 0f && y < 5f &&
                (x < 1.2f || x >= 11.8f || y < 1f || y >= 4f || (y >= 2f && y < 2.5f)));

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(1.2f, outline.XMin, 0.1f);
            Assert.AreEqual(11.8f, outline.XMax, 0.1f);
            Assert.AreEqual(1f, outline.YMin, 0.1f);
            Assert.AreEqual(4f, outline.YMax, 0.15f);
        }

        [Test]
        public void Outline_CollapsesThinCornerStepOverhangs()
        {
            const string steppedL =
                "##.......\n" +
                "##.......\n" +
                "##...a...\n" +
                "#........\n" +
                "#########";
            TextMap text = TextMap.Parse(steppedL);
            LocationMap map = TextSources.Generate(steppedL).Map;
            var outlines = new RoomOutlines((x, y) =>
                x >= 0f && x < 9f && y >= 0f && y < 5f &&
                (x >= 8f || y < 1f || y >= 4f || (y < 2.6f && x < 1.2f) || (y >= 2f && x < 2.5f)));

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.AreEqual(2, rects.Count);
        }

        [Test]
        public void Outline_StopsAtThinRoofCapStackedAboveNorthWall()
        {
            TextMap text = TextMap.Parse(Room);
            LocationMap map = TextSources.Generate(Room).Map;
            var outlines = new RoomOutlines(
                (x, y) => IsWall(text, x, y) || (y >= 5f && y < 6f && x >= 0f && x < 9f),
                isThinCap: (x, y) => y >= 5f && y < 6f && x >= 0f && x < 9f);

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(4f, outline.YMax, 0.1f);
        }

        [Test]
        public void Subtract_LeavesOnlyTheUncoveredParts()
        {
            List<WorldRect> pieces = WorldRect.Subtract(new WorldRect(0f, 0f, 10f, 10f), new[] { new WorldRect(2f, 2f, 4f, 4f) });

            Assert.AreEqual(100f - 4f, pieces.Sum(piece => piece.Width * piece.Height), 0.001f);
            Assert.IsFalse(pieces.Any(piece => piece.Overlaps(new WorldRect(2f, 2f, 4f, 4f))));
        }

        [Test]
        public void Outline_LeavesInteriorWallIslandUncovered()
        {
            const string withIsland =
                "###########\n" +
                "#.........#\n" +
                "#.........#\n" +
                "#...###...#\n" +
                "#...###...#\n" +
                "#...###...#\n" +
                "#...###...#\n" +
                "#....a....#\n" +
                "#.........#\n" +
                "###########";
            TextMap text = TextMap.Parse(withIsland);
            LocationMap map = TextSources.Generate(withIsland).Map;
            bool IsWalledIsland(float x, float y) =>
                IsWall(text, x, y) && !(x >= 4.2f && x < 6.8f && y >= 4.2f && y < 5.8f);
            var outlines = new RoomOutlines(IsWalledIsland);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.GreaterOrEqual(rects.Count, 4);
            Assert.IsFalse(rects.Any(rect => rect.Contains(5.5f, 4.5f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(5.5f, 5.5f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(5.5f, 6.5f)));
        }

        [Test]
        public void Outline_LeavesInteriorDividingWallUncoveredAcrossDoorway()
        {
            const string divided =
                "###########\n" +
                "#....#....#\n" +
                "#....#....#\n" +
                "###+##.####\n" +
                "#....a....#\n" +
                "###########";
            TextMap text = TextMap.Parse(divided);
            LocationMap map = TextSources.Generate(divided).Map;
            var outlines = new RoomOutlines((x, y) =>
                IsWall(text, x, y) || (x >= 4.7f && x < 5.3f && y >= 2.8f && y < 5f));

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.GreaterOrEqual(rects.Count, 3);
            Assert.IsFalse(rects.Any(rect => rect.Contains(5f, 3.5f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(2.5f, 2.5f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(6.5f, 2.5f)));
        }

        [Test]
        public void Generator_StoresSeparateNonOverlappingOutlinesForBedroomParts()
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
            var sources = new TextSources(text).AddHints('B', "Bed").AddHints('D', "Desk");
            LocationMap map = LocationGenerator.CreateDefault(namer).Generate(
                sources.Input(new GenerationSettings(minRoomArea: 8, subAreaOpeningWidth: 2)),
                new RoomOutlines((x, y) => IsWall(text, x, y))).Map;

            SpaceId bed = map.SpaceAt(text.Find('B'));
            SpaceId study = map.SpaceAt(text.Find('D'));
            SpaceId corridor = map.SpaceAt(text.Find('c'));
            SpaceId hallway = map.SpaceAt(text.Find('h'));
            SpaceId lobby = map.SpaceAt(text.Find('~'));

            Assert.IsTrue(map.TryGetOutlines(bed, out IReadOnlyList<WorldRect> bedOutlines));
            Assert.IsTrue(map.TryGetOutlines(study, out IReadOnlyList<WorldRect> studyOutlines));
            Assert.IsTrue(map.TryGetOutlines(corridor, out IReadOnlyList<WorldRect> corridorOutlines));
            Assert.IsTrue(map.TryGetOutlines(hallway, out IReadOnlyList<WorldRect> hallwayOutlines));
            Assert.IsFalse(map.TryGetOutlines(lobby, out _));
            CollectionAssert.AreEquivalent(new[] { bed, study, corridor, hallway }, map.Outlines.Keys);

            WorldRect[] all = map.Outlines.Values.SelectMany(list => list).ToArray();
            for (int i = 0; i < all.Length; i++)
            {
                for (int j = i + 1; j < all.Length; j++) Assert.IsFalse(all[i].Overlaps(all[j]));
            }
            Assert.GreaterOrEqual(bedOutlines.Count + studyOutlines.Count + corridorOutlines.Count + hallwayOutlines.Count, 4);
        }

        [Test]
        public void Outline_AdaptsSouthEdgeAroundSteppedCorners()
        {
            const string withIsland =
                "#############\n" +
                "#...........#\n" +
                "#...........#\n" +
                "#....###....#\n" +
                "#.....a.....#\n" +
                "#############";
            TextMap text = TextMap.Parse(withIsland);
            LocationMap map = TextSources.Generate(withIsland).Map;
            bool IsWallWithNarrowCap(float x, float y) =>
                IsWall(text, x, y) ||
                (x >= 5f && x < 8f && y >= 2f && y < 3.8f) ||
                (x >= 5.5f && x < 7.5f && y >= 3.8f && y < 4.5f);
            var outlines = new RoomOutlines(IsWallWithNarrowCap);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.IsTrue(rects.Any(rect => rect.Contains(5.2f, 4.1f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(7.8f, 4.1f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(6.5f, 4.1f)));
        }

        [Test]
        public void Outline_RetreatsEastEdgeFromOverlayDividerEndingOnCellBoundary()
        {
            const string roomWithVoidBeyondDivider =
                "##########\n" +
                "#..a..####\n" +
                "#.....####\n" +
                "##########";
            TextMap text = TextMap.Parse(roomWithVoidBeyondDivider);
            LocationMap map = TextSources.Generate(roomWithVoidBeyondDivider).Map;
            bool IsWallWithDividerAtSix(float x, float y) =>
                IsWall(text, x, y) || (x >= 5.23f && x <= 6f && y >= 1f && y < 3f);
            var outlines = new RoomOutlines(IsWallWithDividerAtSix);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.That(rects.Max(rect => rect.XMax), Is.InRange(5.15f, 5.3f));
        }

        [Test]
        public void Outline_StopsAtVoidWithoutBridgingOrClimbingOverIt()
        {
            const string splitBay =
                "##########\n" +
                "#........#\n" +
                "####..####\n" +
                "####..####\n" +
                "#....a...#\n" +
                "##########";
            TextMap text = TextMap.Parse(splitBay);
            LocationMap map = TextSources.Generate(splitBay).Map;
            bool IsVoid(float x, float y) => x >= 1f && x < 9f && y >= 3f && y < 4f && (x < 4f || x >= 6f);
            bool IsWallVisible(float x, float y) => IsWall(text, x, y) && !IsVoid(x, y);
            var outlines = new RoomOutlines(IsWallVisible, isVoid: IsVoid);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.IsFalse(rects.Any(rect => rect.Contains(2.5f, 3.5f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(7.5f, 3.5f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(5f, 3.5f)));
        }

        [Test]
        public void Outline_ExcludesInteriorHorizontalDoorCap()
        {
            const string bathroomLike =
                "########\n" +
                "#.#.#..#\n" +
                "#.#.#..#\n" +
                "#......#\n" +
                "#....a.#\n" +
                "########";
            TextMap text = TextMap.Parse(bathroomLike);
            LocationMap map = TextSources.Generate(bathroomLike).Map;
            var caps = new[]
            {
                new WorldRect(1f, 3.6f, 3f, 4f),
                new WorldRect(3f, 3.6f, 5f, 4f)
            };
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y), wallCaps: caps);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.IsFalse(rects.Any(rect => rect.Contains(1.5f, 3.8f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(3.5f, 3.8f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(1.5f, 3.2f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(1.5f, 4.5f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(6f, 3.8f)));
        }

        [Test]
        public void Outline_ReachesVisibleWallArtPastProtrudingCollider()
        {
            const string room =
                "######\n" +
                "#..a.#\n" +
                "#....#\n" +
                "######";
            TextMap text = TextMap.Parse(room);
            LocationMap map = TextSources.Generate(room).Map;
            bool ProtrudingCollider(float x, float y) => x < 1.4f || x >= 4.6f || y < 1.3f || y >= 3f;
            bool VisibleArt(float x, float y) => x < 0.8f || x >= 5.2f || y < 0.8f || y >= 3.2f;
            var outlines = new RoomOutlines(ProtrudingCollider, VisibleArt);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.AreEqual(1, rects.Count);
            Assert.That(rects[0].XMin, Is.LessThan(0.9f));
            Assert.That(rects[0].XMax, Is.GreaterThan(5.1f));
            Assert.That(rects[0].YMin, Is.LessThan(0.9f));
        }

        [Test]
        public void Outline_PreservesOpenCornerOutsideSouthWallEnd()
        {
            const string withIsland =
                "#############\n" +
                "#...........#\n" +
                "#...........#\n" +
                "#....###....#\n" +
                "#.....a.....#\n" +
                "#############";
            TextMap text = TextMap.Parse(withIsland);
            LocationMap map = TextSources.Generate(withIsland).Map;
            bool IsWallWithExteriorSidesAndFlushCap(float x, float y) =>
                IsWall(text, x, y) ||
                (((x >= 4.4f && x < 5f) || (x >= 8f && x < 8.6f)) && y >= 2f && y < 3f) ||
                (x >= 5f && x < 8f && y >= 3f && y < 3.6f);
            var outlines = new RoomOutlines(IsWallWithExteriorSidesAndFlushCap);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.IsTrue(rects.Any(rect => rect.Contains(4.7f, 3.3f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(8.3f, 3.3f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(6.5f, 3.3f)));
        }

        [Test]
        public void Outline_RetreatsPastSideWallEndingAtCellBoundaryBeforeVoid()
        {
            const string room =
                "#####\n" +
                "#..a#\n" +
                "#...#\n" +
                "#####";
            TextMap text = TextMap.Parse(room);
            LocationMap map = TextSources.Generate(room).Map;
            bool WallWithRightBorder(float x, float y) =>
                x < 0.8f || y < 0.8f || y >= 3.2f || (x >= 3.5f && x <= 4f && y >= 1f && y <= 3f);
            bool VoidBeyondRight(float x, float y) => x >= 4f;
            var outlines = new RoomOutlines(WallWithRightBorder, isVoid: VoidBeyondRight);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.AreEqual(1, rects.Count);
            Assert.That(rects[0].XMax, Is.LessThan(3.6f));
        }

        [Test]
        public void Outline_PreservesOpenCornerOutsideRecessedArchwaySideWall()
        {
            const string withArchway =
                "#############\n" +
                "#...........#\n" +
                "#.....a.....#\n" +
                "#####...#####\n" +
                "#####...#####";
            TextMap text = TextMap.Parse(withArchway);
            LocationMap map = TextSources.Generate(withArchway).Map;
            bool IsWallWithArchwaySidesAndBottomCaps(float x, float y) =>
                (y >= 4f && (x < 0.8f || x >= 12.2f || y >= 4.2f)) ||
                (y >= 2f && y < 4f && (x < 0.8f || x >= 12.2f)) ||
                (y < 2f && (x < 4.8f || x >= 8.2f)) ||
                (y >= 2f && y < 2.6f && (x < 4f || x >= 9f));
            var outlines = new RoomOutlines(IsWallWithArchwaySidesAndBottomCaps);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.IsTrue(rects.Any(rect => rect.Contains(4.4f, 2.3f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(8.6f, 2.3f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(2.5f, 2.3f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(10.5f, 2.3f)));
        }

        [Test]
        public void Outline_ExcludesVerticalSideWallsFramingNorthAlcove()
        {
            const string studyLike =
                "#############\n" +
                "#####...#####\n" +
                "#.....a.....#\n" +
                "#############";
            TextMap text = TextMap.Parse(studyLike);
            LocationMap map = TextSources.Generate(studyLike).Map;
            var verticalCaps = new[]
            {
                new WorldRect(4.4f, 2f, 5f, 3f),
                new WorldRect(8f, 2f, 8.6f, 3f)
            };
            var outlines = new RoomOutlines((x, y) => IsWall(text, x, y), verticalWallCaps: verticalCaps);

            IReadOnlyList<WorldRect> rects = outlines.Measure(map, map.SpaceAt(text.Find('a')));

            Assert.IsFalse(rects.Any(rect => rect.Contains(4.7f, 2.5f)));
            Assert.IsFalse(rects.Any(rect => rect.Contains(8.3f, 2.5f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(2.5f, 2.5f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(6.5f, 2.5f)));
            Assert.IsTrue(rects.Any(rect => rect.Contains(10.5f, 2.5f)));
        }

        [Test]
        public void Outline_LiftsNorthEdgeToTopOfFullWidthForegroundWallCover()
        {
            const string layout =
                "######\n" +
                "#.a..#\n" +
                "#....#\n" +
                "######";
            TextMap text = TextMap.Parse(layout);
            LocationMap map = TextSources.Generate(layout).Map;
            var outlines = new RoomOutlines(
                (x, y) => IsWall(text, x, y) && x >= 0.24f && x < 5.76f && y >= 0.24f && y < 4f,
                isWallCover: (x, y) => x >= 1f && x <= 5f && y >= 2.5f && y <= 3.74f);

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(3.74f, outline.YMax, 0.05f);
        }

        [Test]
        public void Outline_IgnoresPartialForegroundWallCover()
        {
            const string layout =
                "######\n" +
                "#.a..#\n" +
                "#....#\n" +
                "######";
            TextMap text = TextMap.Parse(layout);
            LocationMap map = TextSources.Generate(layout).Map;
            var outlines = new RoomOutlines(
                (x, y) => IsWall(text, x, y) && x >= 0.24f && x < 5.76f && y >= 0.24f && y < 4f,
                isWallCover: (x, y) => x >= 2f && x <= 3.5f && y >= 2.5f && y <= 3.74f);

            WorldRect outline = outlines.Measure(map, map.SpaceAt(text.Find('a'))).Single();

            Assert.AreEqual(3.24f, outline.YMax, 0.05f);
        }

        private static bool IsWall(TextMap text, float x, float y) => text.At(new Cell((int)System.Math.Floor(x), (int)System.Math.Floor(y))) == '#';
    }
}
