using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RealityDirector))]
public class RoomRoller : MonoBehaviour
{
    private const float StepEpsilon = 0.0001f;

    [SerializeField, Range(0.05f, 1f)] private float anxietyPerRoom = 0.2f;
    [SerializeField, Min(0)] private int maxSquizoRooms = 5;
    [SerializeField, Range(0.01f, 1f)] private float seenFraction = 0.3f;
    [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;

    private readonly Dictionary<IReadOnlyList<RealityRegion>, ShuffleBag<RealityRegion>> bags = new Dictionary<IReadOnlyList<RealityRegion>, ShuffleBag<RealityRegion>>();
    private readonly List<RealityRegion> squizoRooms = new List<RealityRegion>();
    private readonly HashSet<RealityRegion> seenRooms = new HashSet<RealityRegion>();

    private RealityDirector director;
    private PlayerTeleporter teleporter;
    private IReadOnlyList<RealityRegion> floor = new List<RealityRegion>();
    private float nextCheckTime;

    public int WantedSquizoRooms => Mathf.Min(AnxietySteps, maxSquizoRooms, floor.Count);

    private int AnxietySteps => Mathf.FloorToInt(Anxiety / anxietyPerRoom + StepEpsilon);

    private static float Anxiety => AnxietyManager.Instance != null ? AnxietyManager.Instance.NormalizedAnxiety : 0f;

    private static Vector2 PlayerPosition => Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;

    private void Awake()
    {
        director = GetComponent<RealityDirector>();
    }

    private void Start()
    {
        floor = director.RegionsOnFloorAt(PlayerPosition);

        director.Applied += HandleApplied;
        director.AllReset += HandleAllReset;

        teleporter = Player.Instance != null ? Player.Instance.Teleporter : null;
        if (teleporter != null) teleporter.OnTeleported += HandleTeleported;
    }

    private void OnDestroy()
    {
        if (director != null)
        {
            director.Applied -= HandleApplied;
            director.AllReset -= HandleAllReset;
        }

        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
    }

    private void Update()
    {
        if (Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + checkInterval;
        if (director.IsLocked || director.RealityCamera == null) return;

        RotateSeenRooms(director.RealityCamera);
        MatchCount(region => director.RealityCamera.IsHidden(region));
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

        while (squizoRooms.Count > wanted)
        {
            ReturnToNormal(squizoRooms[0]);
        }

        while (squizoRooms.Count < wanted && BagOf(floor).TryGetNext(candidate => IsFree(candidate) && canChange(candidate), out RealityRegion region))
        {
            squizoRooms.Add(region);
            director.Request(region, RealityLayer.Squizo);
        }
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
        if (!teleporter.IsTeleporting) return;

        while (squizoRooms.Count > 0)
        {
            ReturnToNormal(squizoRooms[0]);
        }

        floor = director.RegionsOnFloorAt(PlayerPosition);
        if (director.IsLocked) return;

        MatchCount(_ => true);
        director.ApplyAllNow();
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
}
