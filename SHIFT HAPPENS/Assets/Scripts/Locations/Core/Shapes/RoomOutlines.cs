using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Locations.Shapes
{
    public sealed class RoomOutlines
    {
        private const int Samples = 5;
        private const int MaxBridgeCells = 10;
        private const int MaxDoorBumpDepth = 2;
        private const int MaxDoorBumpWidth = 8;
        private const int MinNorthSpanCells = 2;
        private const float MinBorder = 0.2f;
        private const float MaxSingleBorder = 1.15f;
        private const float MaxBorder = 2f;
        private const float MaxHorizontalRetreat = 1f;
        private const float NorthReach = 6f;
        private const float MergeTolerance = 0.08f;
        private const float MinCornerSpan = 0.35f;
        private const float MinInteriorCapOverlap = 0.15f;
        private const float Epsilon = 0.001f;

        private readonly Func<float, float, bool> isWall;
        private readonly Func<float, float, bool> isAnyWall;
        private readonly Func<float, float, bool> isArtBarrier;
        private readonly Func<float, float, bool> isBarrier;
        private readonly Func<float, float, bool> isThinCap;
        private readonly Func<float, float, bool> isWallCover;
        private readonly IReadOnlyList<WorldRect> wallCaps;
        private readonly IReadOnlyList<WorldRect> verticalWallCaps;

        public RoomOutlines(
            Func<float, float, bool> isWall,
            Func<float, float, bool> isWallArt = null,
            float sideReach = 3f,
            float maxNorthWall = 16f,
            float step = 0.05f,
            Func<float, float, bool> isThinCap = null,
            Func<float, float, bool> isVoid = null,
            IReadOnlyList<WorldRect> wallCaps = null,
            IReadOnlyList<WorldRect> verticalWallCaps = null,
            Func<float, float, bool> isWallCover = null)
        {
            if (isWall == null) throw new ArgumentNullException(nameof(isWall));

            this.isWall = isWallArt ?? isWall;
            isAnyWall = isWallArt != null ? (x, y) => isWall(x, y) || isWallArt(x, y) : isWall;
            isArtBarrier = isVoid != null ? (x, y) => this.isWall(x, y) || isVoid(x, y) : this.isWall;
            isBarrier = isVoid != null ? (x, y) => isAnyWall(x, y) || isVoid(x, y) : isAnyWall;
            this.isThinCap = isThinCap;
            this.isWallCover = isWallCover;
            this.wallCaps = wallCaps;
            this.verticalWallCaps = verticalWallCaps;
            SideReach = sideReach;
            MaxNorthWall = maxNorthWall;
            Step = Math.Max(0.01f, step);
        }

        public float SideReach { get; }
        public float MaxNorthWall { get; }
        public float Step { get; }

        public Dictionary<SpaceId, IReadOnlyList<WorldRect>> Measure(ILocationQuery map)
        {
            Dictionary<SpaceId, List<Cell>> cellsByOwner = CellsByOwner(map);
            var result = new Dictionary<SpaceId, IReadOnlyList<WorldRect>>();
            var closedByFloor = new Dictionary<FloorId, List<WorldRect>>();

            foreach (LocationSpace space in map.Spaces.Where(space => IsPrimaryOwner(space) && (space.Kind == SpaceKind.Closed || space.IsPart)).OrderBy(space => space.Bounds.YMin))
            {
                if (!closedByFloor.TryGetValue(space.Floor, out List<WorldRect> floorList))
                    closedByFloor[space.Floor] = floorList = new List<WorldRect>();
                IReadOnlyList<WorldRect> outlines = MeasureClipped(map, space.Id, cellsByOwner[space.Id], floorList);
                result[space.Id] = outlines;
                floorList.AddRange(outlines);
            }

            foreach (LocationSpace space in map.Spaces.Where(space => IsPrimaryOwner(space) && space.Kind != SpaceKind.Closed && !space.IsPart))
            {
                List<WorldRect> holes = closedByFloor.TryGetValue(space.Floor, out List<WorldRect> floorList)
                    ? floorList
                    : new List<WorldRect>();
                result[space.Id] = MeasureClipped(map, space.Id, cellsByOwner[space.Id], holes);
            }

            return result;
        }

        public IReadOnlyList<WorldRect> Measure(ILocationQuery map, SpaceId room)
        {
            SpaceId owner = OwnerOf(map, room);
            return MeasureCells(map, owner, CellsByOwner(map).TryGetValue(owner, out List<Cell> cells) ? cells : new List<Cell>());
        }

        private static bool IsPrimaryOwner(LocationSpace space) => !space.HasParent || space.IsPart;

        private static SpaceId OwnerOf(ILocationQuery map, SpaceId id) =>
            map.Contains(id) && map.Get(id).IsPart ? id : map.RootOf(id);

        private static Dictionary<SpaceId, List<Cell>> CellsByOwner(ILocationQuery map)
        {
            var result = map.Spaces
                .Where(IsPrimaryOwner)
                .ToDictionary(space => space.Id, _ => new List<Cell>());
            foreach (LocationSpace space in map.Spaces)
            {
                if (result.TryGetValue(OwnerOf(map, space.Id), out List<Cell> cells)) cells.AddRange(space.Cells);
            }
            return result;
        }

        private IReadOnlyList<WorldRect> MeasureClipped(ILocationQuery map, SpaceId space, List<Cell> spaceCells, List<WorldRect> holes)
        {
            List<WorldRect> pieces = MeasureCells(map, space, spaceCells).ToList();
            if (holes.Count == 0 || pieces.Count == 0) return pieces.ToArray();

            List<WorldRect> clipped = pieces.SelectMany(piece => WorldRect.Subtract(piece, holes)).ToList();
            Coalesce(clipped);
            return clipped.ToArray();
        }

        private IReadOnlyList<WorldRect> MeasureCells(ILocationQuery map, SpaceId room, List<Cell> roomCells)
        {
            if (roomCells.Count == 0) return Array.Empty<WorldRect>();

            var stripped = new HashSet<Cell>(roomCells);
            StripDoorBumps(map, room, stripped);
            HashSet<Cell> filled = FillInternalGaps(map, stripped, isBarrier);
            StripDoorBumps(map, room, filled);
            CellLayout layout = map.Layout;
            List<WorldRect> pieces = RectMerger.Merge(filled).Select(rect => WorldOf(layout, rect)).ToList();
            var wallHits = new List<(float y, float? x, int dir)>();
            var verticalShifts = new List<VerticalShift>();

            ApplyVerticalRuns(layout, filled, pieces, wallHits, verticalShifts);
            float border = BorderThickness(wallHits);
            ApplyHorizontalRuns(layout, filled, pieces, verticalShifts, border);
            SubtractWallCaps(pieces);
            Coalesce(pieces);
            return pieces.ToArray();
        }

        private void SubtractWallCaps(List<WorldRect> pieces)
        {
            if (wallCaps == null || wallCaps.Count == 0 || pieces.Count == 0) return;

            var subtracted = new List<WorldRect>(pieces.Count);
            foreach (WorldRect piece in pieces)
            {
                List<WorldRect> pieceCuts = null;
                foreach (WorldRect cap in wallCaps)
                {
                    if (!OverlapsInteriorCap(piece, cap)) continue;
                    if (IsOverlapCovered(piece, cap)) continue;

                    if (pieceCuts == null) pieceCuts = new List<WorldRect>();
                    pieceCuts.Add(cap);
                }
                if (pieceCuts == null) subtracted.Add(piece);
                else subtracted.AddRange(WorldRect.Subtract(piece, pieceCuts));
            }
            pieces.Clear();
            pieces.AddRange(subtracted);
        }

        private bool IsOverlapCovered(WorldRect piece, WorldRect cap)
        {
            if (isWallCover == null) return false;

            float xMin = Math.Max(piece.XMin, cap.XMin);
            float xMax = Math.Min(piece.XMax, cap.XMax);
            float yMin = Math.Max(piece.YMin, cap.YMin);
            float yMax = Math.Min(piece.YMax, cap.YMax);
            float width = xMax - xMin;
            if (width <= Step * 2f || yMax - yMin <= Step * 0.5f) return false;

            float inset = Math.Min(Step * 2f, width * 0.1f);
            float startX = xMin + inset;
            float endX = xMax - inset;
            return IsFullWidthCoverAt(startX, endX, yMin + Step * 0.25f) && IsFullWidthCoverAt(startX, endX, yMax - Step * 0.25f);
        }

        private bool OverlapsInteriorCap(WorldRect piece, WorldRect cap)
        {
            float overlapX = Math.Min(piece.XMax, cap.XMax) - Math.Max(piece.XMin, cap.XMin);
            float overlapY = Math.Min(piece.YMax, cap.YMax) - Math.Max(piece.YMin, cap.YMin);
            return overlapX > Step * 2f && overlapY > MinInteriorCapOverlap;
        }

        public static HashSet<Cell> FillInternalGaps(ILocationQuery map, IEnumerable<Cell> roomCells) =>
            FillInternalGaps(map, roomCells, null);

        private static HashSet<Cell> FillInternalGaps(ILocationQuery map, IEnumerable<Cell> roomCells, Func<float, float, bool> isWall)
        {
            var filled = new HashSet<Cell>(roomCells);
            BridgeRuns(map, filled, false, isWall);
            BridgeRuns(map, filled, true, isWall);
            return filled;
        }

        private static void StripDoorBumps(ILocationQuery map, SpaceId room, HashSet<Cell> filled)
        {
            List<CellRect> doorZones = DoorZonesOf(map, room);
            if (doorZones.Count == 0) return;

            for (int pass = 0; pass < MaxDoorBumpDepth; pass++)
            {
                var toRemove = new List<Cell>();
                CollectDoorBumpCells(filled, doorZones, true, toRemove);
                CollectDoorBumpCells(filled, doorZones, false, toRemove);
                if (toRemove.Count == 0) break;

                foreach (Cell cell in toRemove) filled.Remove(cell);
            }
        }

        private static List<CellRect> DoorZonesOf(ILocationQuery map, SpaceId room)
        {
            var zones = new List<CellRect>();
            foreach (Connection connection in map.Connections)
            {
                if (connection.Kind != ConnectionKind.Door) continue;
                if (OwnerOf(map, connection.A) != room && OwnerOf(map, connection.B) != room) continue;

                int xMin = Math.Min(connection.CellA.X, connection.CellB.X) - 2;
                int yMin = Math.Min(connection.CellA.Y, connection.CellB.Y) - 2;
                int xMax = Math.Max(connection.CellA.X, connection.CellB.X) + 2;
                int yMax = Math.Max(connection.CellA.Y, connection.CellB.Y) + 2;
                zones.Add(new CellRect(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1));
            }
            return zones;
        }

        private static void CollectDoorBumpCells(HashSet<Cell> filled, List<CellRect> doorZones, bool horizontalEdge, List<Cell> toRemove)
        {
            foreach (int direction in new[] { -1, 1 })
            {
                foreach (BoundaryRun run in CollectRuns(filled, horizontalEdge, direction))
                {
                    if (run.Length > MaxDoorBumpWidth) continue;

                    int layer = direction > 0 ? run.Fixed - 1 : run.Fixed;
                    if (!IsIsolatedSupportedRun(filled, doorZones, horizontalEdge, direction, layer, run, out List<Cell> strip)) continue;

                    toRemove.AddRange(strip);
                }
            }
        }

        private static bool IsIsolatedSupportedRun(HashSet<Cell> filled, List<CellRect> doorZones, bool horizontalEdge, int direction, int layer, BoundaryRun run, out List<Cell> strip)
        {
            strip = new List<Cell>(run.Length);
            Cell before = horizontalEdge ? new Cell(run.Start - 1, layer) : new Cell(layer, run.Start - 1);
            Cell after = horizontalEdge ? new Cell(run.End + 1, layer) : new Cell(layer, run.End + 1);
            if (filled.Contains(before) || filled.Contains(after)) return false;
            if (!HasWiderWallBehind(filled, horizontalEdge, direction, layer, run)) return false;

            bool touchesDoor = false;
            for (int c = run.Start; c <= run.End; c++)
            {
                Cell cell = horizontalEdge ? new Cell(c, layer) : new Cell(layer, c);
                Cell behind = horizontalEdge ? new Cell(c, layer - direction) : new Cell(layer - direction, c);
                if (!filled.Contains(behind)) return false;

                if (!touchesDoor && doorZones.Any(zone => zone.Contains(cell))) touchesDoor = true;
                strip.Add(cell);
            }
            return touchesDoor;
        }

        private static bool HasWiderWallBehind(HashSet<Cell> filled, bool horizontalEdge, int direction, int layer, BoundaryRun run)
        {
            for (int depth = 1; depth <= MaxDoorBumpDepth; depth++)
            {
                int back = layer - direction * depth;
                Cell backBefore = horizontalEdge ? new Cell(run.Start - 1, back) : new Cell(back, run.Start - 1);
                Cell backAfter = horizontalEdge ? new Cell(run.End + 1, back) : new Cell(back, run.End + 1);
                if (filled.Contains(backBefore) || filled.Contains(backAfter)) return true;
            }
            return false;
        }

        private static void BridgeRuns(ILocationQuery map, HashSet<Cell> filled, bool horizontal, Func<float, float, bool> isWall)
        {
            foreach (IGrouping<int, Cell> line in filled.ToArray().GroupBy(cell => horizontal ? cell.Y : cell.X))
            {
                int[] coords = line.Select(cell => horizontal ? cell.X : cell.Y).OrderBy(v => v).ToArray();
                for (int i = 1; i < coords.Length; i++)
                {
                    int gap = coords[i] - coords[i - 1] - 1;
                    if (gap >= 1 && gap <= MaxBridgeCells) TryFillGap(map, filled, line.Key, coords[i - 1] + 1, coords[i] - 1, horizontal, isWall);
                }
            }
        }

        private static void TryFillGap(ILocationQuery map, HashSet<Cell> filled, int lineCoord, int from, int to, bool horizontal, Func<float, float, bool> isWall)
        {
            for (int c = from; c <= to; c++)
            {
                Cell candidate = horizontal ? new Cell(c, lineCoord) : new Cell(lineCoord, c);
                if (map.SpaceAt(candidate).IsValid || (isWall != null && CellHasWall(map.Layout, candidate, isWall))) return;
            }
            for (int c = from; c <= to; c++) filled.Add(horizontal ? new Cell(c, lineCoord) : new Cell(lineCoord, c));
        }

        private static bool CellHasWall(CellLayout layout, Cell cell, Func<float, float, bool> isWall)
        {
            float x0 = layout.CornerX(cell.X);
            float y0 = layout.CornerY(cell.Y);
            float size = layout.CellSize;
            for (int ix = 0; ix < 4; ix++)
            {
                float x = x0 + size * (0.05f + 0.3f * ix);
                for (int iy = 0; iy < 4; iy++)
                {
                    if (isWall(x, y0 + size * (0.05f + 0.3f * iy))) return true;
                }
            }
            return false;
        }

        private void ApplyVerticalRuns(CellLayout layout, HashSet<Cell> filled, List<WorldRect> pieces, List<(float y, float? x, int dir)> wallHits, List<VerticalShift> shifts)
        {
            foreach (int direction in new[] { -1, 1 })
            {
                foreach (BoundaryRun run in CollectRuns(filled, false, direction))
                {
                    float edgeX = layout.CornerX(run.Fixed);
                    float yMin = layout.CornerY(run.Start);
                    float yMax = layout.CornerY(run.End + 1);
                    List<(float y, float? hit)> hits = SamplesAlong(yMin, yMax).Select(y => (y, hit: Reach(edgeX, y, direction, 0f, SideReach, Math.Min(SideReach, MaxHorizontalRetreat), isWall, isArtBarrier))).ToList();
                    foreach ((float y, float? hit) entry in hits) wallHits.Add((entry.y, entry.hit, direction));

                    float targetX = Median(hits.Select(entry => entry.hit), edgeX);
                    float alignedX = Math.Abs(targetX - edgeX) <= Step ? edgeX : targetX;
                    shifts.Add(new VerticalShift(edgeX, alignedX, yMin, yMax, direction));
                    AdjustEdge(pieces, true, direction, edgeX, alignedX, yMin, yMax);
                }
            }
        }

        private void ApplyHorizontalRuns(CellLayout layout, HashSet<Cell> filled, List<WorldRect> pieces, List<VerticalShift> shifts, float border)
        {
            foreach (int direction in new[] { -1, 1 })
            {
                foreach (BoundaryRun run in CollectRuns(filled, true, direction))
                {
                    if (direction > 0 && run.Length < MinNorthSpanCells) continue;

                    float edgeY = layout.CornerY(run.Fixed);
                    float origXMin = layout.CornerX(run.Start);
                    float origXMax = layout.CornerX(run.End + 1);
                    float xMin = origXMin;
                    float xMax = origXMax;
                    AlignHorizontalEnds(shifts, edgeY, ref xMin, ref xMax);

                    if (direction < 0)
                    {
                        ApplySouthRun(pieces, edgeY, xMin, xMax, origXMin, origXMax);
                    }
                    else
                    {
                        float wallTop = Median(SamplesAlong(xMin, xMax).Select(x => WallTop(x, edgeY)), edgeY + border);
                        float top = wallTop - border;
                        if (top > edgeY + Step) AddNorthBand(pieces, xMin, edgeY, xMax, top, wallTop);
                    }
                }
            }
        }

        private void AddNorthBand(List<WorldRect> pieces, float xMin, float edgeY, float xMax, float top, float wallTop)
        {
            var band = new List<WorldRect> { new WorldRect(xMin, edgeY, xMax, top) };
            if (verticalWallCaps != null && verticalWallCaps.Count > 0)
            {
                foreach (WorldRect cap in verticalWallCaps)
                {
                    if (Math.Min(cap.YMax, top) - Math.Max(cap.YMin, edgeY) <= MinInteriorCapOverlap) continue;
                    if (cap.XMin < xMin - MergeTolerance || cap.XMax > xMax + MergeTolerance) continue;

                    bool bordersInteriorPiece = pieces.Any(piece =>
                        Math.Min(piece.YMax, top) - Math.Max(piece.YMin, edgeY) > MinInteriorCapOverlap &&
                        ((Math.Abs(cap.XMax - piece.XMin) <= MergeTolerance && (piece.XMax < xMax - MergeTolerance || cap.XMax >= xMax - MergeTolerance)) ||
                         (Math.Abs(cap.XMin - piece.XMax) <= MergeTolerance && (piece.XMin > xMin + MergeTolerance || cap.XMin <= xMin + MergeTolerance))));
                    if (bordersInteriorPiece) TrimBand(band, new WorldRect(cap.XMin, edgeY, cap.XMax, top));
                }
            }
            foreach (WorldRect piece in band)
            {
                float pieceTop = CoveredNorthTop(piece.XMin, piece.YMax, piece.XMax, wallTop);
                AddDisjoint(pieces, new WorldRect(piece.XMin, piece.YMin, piece.XMax, pieceTop));
            }
        }

        private float CoveredNorthTop(float xMin, float top, float xMax, float wallTop)
        {
            if (isWallCover == null || wallTop <= top + Step * 0.5f) return top;

            float width = xMax - xMin;
            if (width <= Step * 2f) return top;

            float inset = Math.Min(Step * 2f, width * 0.1f);
            float startX = xMin + inset;
            float endX = xMax - inset;
            float y = top + Step * 0.5f;
            if (y > wallTop || !IsFullWidthCoverAt(startX, endX, y)) return top;

            float maxY = Math.Min(wallTop, top + MaxSingleBorder);
            while (y < maxY)
            {
                float nextY = Math.Min(maxY, y + Step);
                if (!IsFullWidthCoverAt(startX, endX, nextY))
                {
                    float low = y;
                    float high = nextY;
                    for (int i = 0; i < 4; i++)
                    {
                        float mid = (low + high) * 0.5f;
                        if (IsFullWidthCoverAt(startX, endX, mid)) low = mid;
                        else high = mid;
                    }
                    return Math.Max(top, low);
                }
                if (nextY >= maxY - Epsilon) return Math.Max(top, nextY);
                y = nextY;
            }
            return Math.Max(top, y);
        }

        private bool IsFullWidthCoverAt(float startX, float endX, float y)
        {
            for (float x = startX; x <= endX + Epsilon; x += Step)
            {
                float sampleX = Math.Min(x, endX);
                if (!isWallCover(sampleX, y) || !isAnyWall(sampleX, y)) return false;
                if (sampleX >= endX - Epsilon) break;
            }
            return true;
        }

        private void ApplySouthRun(List<WorldRect> pieces, float edgeY, float xMin, float xMax, float origXMin, float origXMax)
        {
            var segments = new List<(float start, float end, List<float> hits)>();
            float reachDown = SideReach;
            float retreatUp = Math.Max(SideReach, NorthReach);
            float? openStart = null;
            float lastX = xMin;
            List<float> current = null;

            for (float x = xMin + Step * 0.5f; x < xMax - Epsilon; x += Step)
            {
                bool open = !ContainsPoint(pieces, x, edgeY - Step);
                if (!open)
                {
                    if (current != null)
                    {
                        segments.Add((openStart.Value, (lastX + x) * 0.5f, current));
                        current = null;
                        openStart = null;
                    }
                    lastX = x;
                    continue;
                }

                float hitY = Reach(x, edgeY, 0f, -1f, reachDown, retreatUp, isWall, isArtBarrier) ?? edgeY;
                if (current == null)
                {
                    openStart = lastX <= xMin + Step ? xMin : (lastX + x) * 0.5f;
                    current = new List<float> { hitY };
                }
                else if (Math.Abs(hitY - current[0]) <= Step * 2f)
                {
                    current.Add(hitY);
                }
                else
                {
                    float split = (lastX + x) * 0.5f;
                    segments.Add((openStart.Value, split, current));
                    openStart = split;
                    current = new List<float> { hitY };
                }
                lastX = x;
            }

            if (current != null) segments.Add((openStart.Value, xMax, current));
            if (segments.Count == 0) return;

            MergeNarrowSegments(segments);
            float medianY = MedianValue(segments.SelectMany(seg => seg.hits).ToList());
            bool leftShifted = Math.Abs(xMin - origXMin) > Step;
            bool rightShifted = Math.Abs(xMax - origXMax) > Step;
            foreach ((float start, float end, List<float> hits) seg in segments)
            {
                float segY = MedianValue(seg.hits);
                bool isLeftCorner = leftShifted && seg.start <= xMin + Step && seg.end - seg.start <= MaxSingleBorder + Step;
                bool isRightCorner = rightShifted && seg.end >= xMax - Step && seg.end - seg.start <= MaxSingleBorder + Step;
                if (segY <= edgeY + Step && (isLeftCorner || isRightCorner)) continue;

                float targetY = segY > edgeY + Step && segY < medianY ? segY : medianY;
                AdjustEdge(pieces, false, -1, edgeY, targetY, seg.start, seg.end);
            }
        }

        private void MergeNarrowSegments(List<(float start, float end, List<float> hits)> segments)
        {
            bool changed = true;
            while (changed && segments.Count > 1)
            {
                changed = false;
                for (int i = 0; i < segments.Count; i++)
                {
                    if (segments[i].end - segments[i].start >= MinCornerSpan) continue;

                    int neighbor = PickMergeNeighbor(segments, i);
                    if (neighbor < 0) continue;

                    MergeIntoNeighbor(segments, i, neighbor);
                    changed = true;
                    break;
                }
            }
            for (int i = segments.Count - 2; i >= 0; i--)
            {
                if (Math.Abs(segments[i].end - segments[i + 1].start) <= Epsilon &&
                    Math.Abs(MedianValue(segments[i].hits) - MedianValue(segments[i + 1].hits)) <= Step * 2f)
                {
                    segments[i].hits.AddRange(segments[i + 1].hits);
                    segments[i] = (segments[i].start, segments[i + 1].end, segments[i].hits);
                    segments.RemoveAt(i + 1);
                }
            }
        }

        private static int PickMergeNeighbor(List<(float start, float end, List<float> hits)> segments, int index)
        {
            bool touchPrev = index > 0 && Math.Abs(segments[index - 1].end - segments[index].start) <= Epsilon;
            bool touchNext = index + 1 < segments.Count && Math.Abs(segments[index].end - segments[index + 1].start) <= Epsilon;
            if (!touchPrev && !touchNext) return -1;
            if (!touchPrev) return index + 1;
            if (!touchNext) return index - 1;
            float prevWidth = segments[index - 1].end - segments[index - 1].start;
            float nextWidth = segments[index + 1].end - segments[index + 1].start;
            return prevWidth >= nextWidth ? index - 1 : index + 1;
        }

        private static void MergeIntoNeighbor(List<(float start, float end, List<float> hits)> segments, int from, int into)
        {
            float start = Math.Min(segments[from].start, segments[into].start);
            float end = Math.Max(segments[from].end, segments[into].end);
            segments[into].hits.AddRange(segments[from].hits);
            segments[into] = (start, end, segments[into].hits);
            segments.RemoveAt(from);
        }

        private static float MedianValue(List<float> values)
        {
            float[] sorted = values.OrderBy(v => v).ToArray();
            return sorted[sorted.Length / 2];
        }

        private static void AlignHorizontalEnds(List<VerticalShift> shifts, float edgeY, ref float xMin, ref float xMax)
        {
            float origXMin = xMin;
            float origXMax = xMax;
            bool leftAligned = AlignEnd(shifts, edgeY, origXMin, -1, ref xMin);
            bool rightAligned = AlignEnd(shifts, edgeY, origXMax, 1, ref xMax);
            if (!leftAligned && AlignEnd(shifts, edgeY, origXMin, 1, ref origXMin) && origXMin < xMax - Epsilon) xMin = origXMin;
            if (!rightAligned && AlignEnd(shifts, edgeY, origXMax, -1, ref origXMax) && origXMax > xMin + Epsilon) xMax = origXMax;
        }

        private static bool AlignEnd(List<VerticalShift> shifts, float edgeY, float oldX, int direction, ref float target)
        {
            foreach (VerticalShift shift in shifts)
            {
                if (shift.Direction != direction) continue;
                if (Math.Abs(shift.YMin - edgeY) > Epsilon && Math.Abs(shift.YMax - edgeY) > Epsilon) continue;
                if (Math.Abs(shift.OldX - oldX) > Epsilon) continue;
                target = shift.NewX;
                return true;
            }
            return false;
        }

        private void AdjustEdge(List<WorldRect> pieces, bool verticalEdge, int direction, float oldCoord, float newCoord, float spanMin, float spanMax)
        {
            bool outward = direction < 0 ? newCoord < oldCoord - Step : newCoord > oldCoord + Step;
            bool inward = direction < 0 ? newCoord > oldCoord + Step : newCoord < oldCoord - Step;
            if (!outward && !inward) return;

            WorldRect band = verticalEdge
                ? new WorldRect(Math.Min(oldCoord, newCoord), spanMin, Math.Max(oldCoord, newCoord), spanMax)
                : new WorldRect(spanMin, Math.Min(oldCoord, newCoord), spanMax, Math.Max(oldCoord, newCoord));

            if (outward) AddDisjoint(pieces, band);
            else TrimBand(pieces, band);
        }

        private static void AddDisjoint(List<WorldRect> pieces, WorldRect addition)
        {
            if (addition.IsEmpty) return;
            pieces.AddRange(WorldRect.Subtract(addition, pieces));
        }

        private static void TrimBand(List<WorldRect> pieces, WorldRect trim)
        {
            if (trim.IsEmpty) return;

            var trimmed = pieces.SelectMany(piece => piece.Minus(trim)).ToList();
            pieces.Clear();
            pieces.AddRange(trimmed);
        }

        private static List<BoundaryRun> CollectRuns(HashSet<Cell> filled, bool horizontalEdge, int direction)
        {
            var runs = new List<BoundaryRun>();
            IEnumerable<IGrouping<int, Cell>> lines = filled
                .Where(cell => !filled.Contains(horizontalEdge ? new Cell(cell.X, cell.Y + direction) : new Cell(cell.X + direction, cell.Y)))
                .GroupBy(cell => horizontalEdge ? cell.Y : cell.X);

            foreach (IGrouping<int, Cell> line in lines)
            {
                int[] sorted = line.Select(cell => horizontalEdge ? cell.X : cell.Y).OrderBy(v => v).ToArray();
                int start = 0;
                for (int i = 1; i <= sorted.Length; i++)
                {
                    if (i == sorted.Length || sorted[i] != sorted[i - 1] + 1)
                    {
                        runs.Add(new BoundaryRun(direction > 0 ? line.Key + 1 : line.Key, sorted[start], sorted[i - 1], direction));
                        start = i;
                    }
                }
            }
            return runs;
        }

        private float? Reach(float x, float y, float dx, float dy, float maxOutward, float maxRetreat, Func<float, float, bool> wall, Func<float, float, bool> barrier = null)
        {
            if (wall(x, y)) return Retreat(x, y, dx, dy, maxRetreat, wall);

            Func<float, float, bool> hit = barrier ?? wall;
            for (float distance = 0f; distance <= maxOutward; distance += Step)
            {
                float px = x + dx * distance;
                float py = y + dy * distance;
                if (hit(px, py)) return dx != 0f ? px - dx * Step * 0.5f : py - dy * Step * 0.5f;
            }
            return null;
        }

        private float? Retreat(float x, float y, float dx, float dy, float maxReach, Func<float, float, bool> wall)
        {
            for (float distance = Step; distance <= maxReach; distance += Step)
            {
                float px = x - dx * distance;
                float py = y - dy * distance;
                if (!wall(px, py)) return dx != 0f ? px + dx * Step * 0.5f : py + dy * Step * 0.5f;
            }
            return null;
        }

        private float? WallTop(float x, float y)
        {
            float verticalReach = Math.Max(SideReach, NorthReach);
            float? entry = Reach(x, y, 0f, 1f, verticalReach, verticalReach, isAnyWall);
            if (entry == null) return null;

            float height = entry.Value;
            bool stopAtCap = isThinCap != null && !isThinCap(x, height + Step);
            while (height - y <= MaxNorthWall && isAnyWall(x, height + Step) && !(stopAtCap && isThinCap(x, height + Step)))
            {
                height += Step;
            }
            return height + Step * 0.5f;
        }

        private float BorderThickness(List<(float y, float? x, int dir)> hits)
        {
            float[] thicknesses = hits
                .Where(hit => hit.x.HasValue)
                .Select(hit => SingleBorderOf(Through(hit.x.Value, hit.y, hit.dir)))
                .Where(value => value >= MinBorder && value <= MaxBorder)
                .OrderBy(value => value)
                .ToArray();
            return thicknesses.Length == 0 ? 0f : thicknesses[thicknesses.Length / 2];
        }

        private static float SingleBorderOf(float measured) =>
            measured > MaxSingleBorder && measured <= MaxBorder ? measured * 0.5f : measured;

        private float Through(float x, float y, float dx)
        {
            float distance = Step;
            while (distance <= SideReach && isWall(x + dx * distance, y)) distance += Step;
            return distance - Step * 0.5f;
        }

        private void Coalesce(List<WorldRect> pieces)
        {
            pieces.RemoveAll(piece => piece.Width <= Step * 2f || piece.Height <= Step * 2f);
            if (pieces.Count <= 1) return;

            float[] xs = ClusterCoords(pieces.SelectMany(p => new[] { p.XMin, p.XMax }));
            float[] ys = ClusterCoords(pieces.SelectMany(p => new[] { p.YMin, p.YMax }));
            if (xs.Length < 2 || ys.Length < 2) return;

            var grid = new bool[xs.Length - 1, ys.Length - 1];
            for (int ix = 0; ix < xs.Length - 1; ix++)
            {
                float mx = (xs[ix] + xs[ix + 1]) * 0.5f;
                for (int iy = 0; iy < ys.Length - 1; iy++)
                {
                    float my = (ys[iy] + ys[iy + 1]) * 0.5f;
                    grid[ix, iy] = pieces.Any(p => mx >= p.XMin - Epsilon && mx <= p.XMax + Epsilon && my >= p.YMin - Epsilon && my <= p.YMax + Epsilon);
                }
            }

            List<WorldRect> merged = MergeGrid(grid, xs, ys);
            if (TrimThinStepOverhangs(merged))
            {
                pieces.Clear();
                pieces.AddRange(merged);
                Coalesce(pieces);
                return;
            }

            pieces.Clear();
            pieces.AddRange(merged);
        }

        private bool TrimThinStepOverhangs(List<WorldRect> pieces)
        {
            bool changed = false;
            for (int i = 0; i < pieces.Count; i++)
            {
                WorldRect piece = pieces[i];
                if (piece.Height > MaxSingleBorder) continue;

                float xMin = piece.XMin;
                float xMax = piece.XMax;
                bool hasNarrowAbove = HasSteppedNeighbor(pieces, piece, true, ref xMin, ref xMax) && HasWiderNeighbor(pieces, piece, false, piece.XMin, piece.XMax);
                bool hasNarrowBelow = HasSteppedNeighbor(pieces, piece, false, ref xMin, ref xMax) && HasWiderNeighbor(pieces, piece, true, piece.XMin, piece.XMax);
                if (!hasNarrowAbove && !hasNarrowBelow) continue;

                float trimX = xMin > piece.XMin + Epsilon ? (piece.XMin + xMin) * 0.5f : (xMax + piece.XMax) * 0.5f;
                float trimY = (piece.YMin + piece.YMax) * 0.5f;
                if (!isAnyWall(trimX, trimY)) continue;

                pieces[i] = new WorldRect(xMin, piece.YMin, xMax, piece.YMax);
                changed = true;
            }
            return changed;
        }

        private static bool HasSteppedNeighbor(List<WorldRect> pieces, WorldRect piece, bool checkAbove, ref float xMin, ref float xMax)
        {
            float targetY = checkAbove ? piece.YMax : piece.YMin;
            foreach (WorldRect other in pieces)
            {
                float touchY = checkAbove ? other.YMin : other.YMax;
                if (Math.Abs(touchY - targetY) > MergeTolerance) continue;

                bool steppedLeft = other.XMin > xMin + Epsilon && other.XMin - xMin <= MaxSingleBorder && Math.Abs(other.XMax - xMax) <= MergeTolerance;
                bool steppedRight = other.XMax < xMax - Epsilon && xMax - other.XMax <= MaxSingleBorder && Math.Abs(other.XMin - xMin) <= MergeTolerance;
                if (steppedLeft)
                {
                    xMin = other.XMin;
                    return true;
                }
                if (steppedRight)
                {
                    xMax = other.XMax;
                    return true;
                }
            }
            return false;
        }

        private static bool HasWiderNeighbor(List<WorldRect> pieces, WorldRect piece, bool checkAbove, float origXMin, float origXMax)
        {
            float targetY = checkAbove ? piece.YMax : piece.YMin;
            return pieces.Any(other =>
            {
                float touchY = checkAbove ? other.YMin : other.YMax;
                return Math.Abs(touchY - targetY) <= MergeTolerance &&
                       (other.XMin < origXMin - Epsilon || other.XMax > origXMax + Epsilon);
            });
        }

        private static float[] ClusterCoords(IEnumerable<float> values)
        {
            float[] sorted = values.OrderBy(v => v).ToArray();
            var result = new List<float>();
            foreach (float value in sorted)
            {
                if (result.Count == 0 || value - result[result.Count - 1] > MergeTolerance) result.Add(value);
            }
            return result.ToArray();
        }

        private static List<WorldRect> MergeGrid(bool[,] grid, float[] xs, float[] ys)
        {
            int nx = xs.Length - 1, ny = ys.Length - 1;
            var active = new Dictionary<(int x0, int x1), (int x0, int x1, int y0, int y1)>();
            var finished = new List<WorldRect>();

            for (int iy = 0; iy < ny; iy++)
            {
                var rowRuns = new HashSet<(int x0, int x1)>();
                for (int ix = 0; ix < nx; ix++)
                {
                    if (!grid[ix, iy]) continue;
                    int x0 = ix;
                    while (ix + 1 < nx && grid[ix + 1, iy]) ix++;
                    rowRuns.Add((x0, ix));
                }

                foreach (var run in active.Keys.Where(k => !rowRuns.Contains(k)).ToArray())
                {
                    var box = active[run];
                    finished.Add(new WorldRect(xs[box.x0], ys[box.y0], xs[box.x1 + 1], ys[box.y1 + 1]));
                    active.Remove(run);
                }

                foreach (var run in rowRuns)
                {
                    active[run] = active.TryGetValue(run, out var existing)
                        ? (run.x0, run.x1, existing.y0, iy)
                        : (run.x0, run.x1, iy, iy);
                }
            }

            foreach (var box in active.Values) finished.Add(new WorldRect(xs[box.x0], ys[box.y0], xs[box.x1 + 1], ys[box.y1 + 1]));
            return finished;
        }

        private static bool ContainsPoint(List<WorldRect> pieces, float x, float y) =>
            pieces.Any(piece => x >= piece.XMin - Epsilon && x <= piece.XMax + Epsilon && y >= piece.YMin - Epsilon && y <= piece.YMax + Epsilon);

        private static WorldRect WorldOf(CellLayout layout, CellRect rect) =>
            new WorldRect(layout.CornerX(rect.XMin), layout.CornerY(rect.YMin), layout.CornerX(rect.XMax + 1), layout.CornerY(rect.YMax + 1));

        private static IEnumerable<float> SamplesAlong(float from, float to)
        {
            for (int i = 1; i <= Samples; i++) yield return from + (to - from) * i / (Samples + 1);
        }

        private static float Median(IEnumerable<float?> hits, float fallback)
        {
            float[] found = hits.Where(hit => hit.HasValue).Select(hit => hit.Value).OrderBy(v => v).ToArray();
            return found.Length == 0 ? fallback : found[found.Length / 2];
        }

        private readonly struct BoundaryRun
        {
            public readonly int Fixed;
            public readonly int Start;
            public readonly int End;
            public readonly int Direction;

            public BoundaryRun(int fixedCoord, int start, int end, int direction)
            {
                Fixed = fixedCoord;
                Start = start;
                End = end;
                Direction = direction;
            }

            public int Length => End - Start + 1;
        }

        private readonly struct VerticalShift
        {
            public readonly float OldX;
            public readonly float NewX;
            public readonly float YMin;
            public readonly float YMax;
            public readonly int Direction;

            public VerticalShift(float oldX, float newX, float yMin, float yMax, int direction)
            {
                OldX = oldX;
                NewX = newX;
                YMin = yMin;
                YMax = yMax;
                Direction = direction;
            }
        }
    }
}
