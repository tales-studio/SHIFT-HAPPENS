using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RealityDirector))]
public class RoomRoller : MonoBehaviour
{
    private const float StepEpsilon = 0.0001f;

    [SerializeField, Min(0)] private int baseSquizoRooms = 1;
    [SerializeField, Range(0.05f, 1f)] private float anxietyPerExtraRoom = 0.2f;
    [SerializeField, Min(0)] private int maxSquizoRooms = 5;
    [SerializeField, Range(0.01f, 1f)] private float seenFraction = 0.3f;

    private readonly Dictionary<IReadOnlyList<RealityRegion>, ShuffleBag<RealityRegion>> bags = new Dictionary<IReadOnlyList<RealityRegion>, ShuffleBag<RealityRegion>>();
    private readonly List<RealityRegion> squizoRooms = new List<RealityRegion>();
    private readonly HashSet<RealityRegion> seenRooms = new HashSet<RealityRegion>();

    private RealityDirector director;
    private PlayerTeleporter teleporter;
    private IReadOnlyList<RealityRegion> floor = new List<RealityRegion>();
    private System.Predicate<RealityRegion> isHiddenPredicate;
    private System.Predicate<RealityRegion> alwaysAllowPredicate;

    private int WantedSquizoRooms => Mathf.Min(baseSquizoRooms + AnxietyBonus, maxSquizoRooms, floor.Count);

    private int AnxietyBonus => Mathf.FloorToInt(Anxiety / anxietyPerExtraRoom + StepEpsilon);

    private static float Anxiety => AnxietyManager.Instance != null ? AnxietyManager.Instance.NormalizedAnxiety : 0f;

    private static Vector2 PlayerPosition => Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;

    private void Awake()
    {
        director = GetComponent<RealityDirector>();
        isHiddenPredicate = region => director.RealityCamera.IsHidden(region);
        alwaysAllowPredicate = _ => true;
    }

    private void Start()
    {
        floor = director.RegionsOnFloorAt(PlayerPosition);

        director.Applied += HandleApplied;
        director.AllReset += HandleAllReset;
        director.Ticked += HandleTicked;

        teleporter = Player.Instance != null ? Player.Instance.Teleporter : null;
        if (teleporter != null) teleporter.OnTeleported += HandleTeleported;
    }

    private void OnDestroy()
    {
        if (director != null)
        {
            director.Applied -= HandleApplied;
            director.AllReset -= HandleAllReset;
            director.Ticked -= HandleTicked;
        }

        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
    }

    private void HandleTicked()
    {
        FollowPlayerFloor();
        if (director.IsLocked || director.RealityCamera == null) return;

        RotateSeenRooms(director.RealityCamera);
        MatchCount(isHiddenPredicate);
    }

    private void RotateSeenRooms(RealityCamera realityCamera)
    {
        for (int i = squizoRooms.Count - 1; i >= 0; i--)
        {
            RealityRegion room = squizoRooms[i];
            if (room.Layer != RealityLayer.Squizo || room.IsPending) continue;

            if (!seenRooms.Contains(room))
            {
                if (realityCamera.VisibleFraction(room) >= seenFraction) seenRooms.Add(room);
            }
            else if (realityCamera.IsHidden(room))
            {
                ReturnToNormal(room);
            }
        }
    }

    private void MatchCount(System.Predicate<RealityRegion> canChange)
    {
        int wanted = WantedSquizoRooms;

        while (squizoRooms.Count > wanted && TryGetOldestSeen(out RealityRegion seen))
        {
            ReturnToNormal(seen);
        }

        while (squizoRooms.Count < wanted && TryPick(candidate => IsFree(candidate) && canChange(candidate), out RealityRegion region))
        {
            squizoRooms.Add(region);
            director.Request(region, RealityLayer.Squizo);
        }
    }

    private bool TryGetOldestSeen(out RealityRegion room)
    {
        foreach (RealityRegion candidate in squizoRooms)
        {
            if (!seenRooms.Contains(candidate)) continue;

            room = candidate;
            return true;
        }

        room = null;
        return false;
    }

    private bool TryPick(System.Predicate<RealityRegion> canPick, out RealityRegion region)
    {
        ShuffleBag<RealityRegion> bag = BagOf(floor);
        if (bag.TryGetNext(canPick, out region)) return true;
        if (!AnyOnFloor(canPick)) return false;

        bag.StartNewRound();
        return bag.TryGetNext(canPick, out region);
    }

    private bool AnyOnFloor(System.Predicate<RealityRegion> canPick)
    {
        foreach (RealityRegion region in floor)
        {
            if (canPick(region)) return true;
        }

        return false;
    }

    private bool IsFree(RealityRegion region)
    {
        return region.Layer == RealityLayer.Normal && !region.IsPending && !squizoRooms.Contains(region);
    }

    private void ReturnToNormal(RealityRegion region)
    {
        squizoRooms.Remove(region);
        seenRooms.Remove(region);
        director.Request(region, RealityLayer.Normal);
    }

    private void HandleApplied(RealityRegion region)
    {
        if (region.Layer == RealityLayer.Squizo && squizoRooms.Contains(region)) BagOf(floor).MarkUsed(region);
    }

    private void HandleAllReset()
    {
        squizoRooms.Clear();
        seenRooms.Clear();
    }

    private void HandleTeleported()
    {
        FollowPlayerFloor();
        if (!teleporter.IsTeleporting || director.IsLocked) return;

        MatchCount(alwaysAllowPredicate);
        director.ApplyAllNow();
    }

    private void FollowPlayerFloor()
    {
        IReadOnlyList<RealityRegion> current = director.RegionsOnFloorAt(PlayerPosition);
        if (current == floor) return;

        while (squizoRooms.Count > 0)
        {
            ReturnToNormal(squizoRooms[0]);
        }

        floor = current;
    }

    private ShuffleBag<RealityRegion> BagOf(IReadOnlyList<RealityRegion> regions)
    {
        if (!bags.TryGetValue(regions, out ShuffleBag<RealityRegion> bag))
        {
            bag = new ShuffleBag<RealityRegion>(regions);
            bags[regions] = bag;
        }

        return bag;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;

        foreach (RealityRegion room in seenRooms)
        {
            foreach (Rect shape in room.Shapes)
            {
                Gizmos.DrawWireCube(shape.center, shape.size * 0.95f);
            }
        }
    }
}
