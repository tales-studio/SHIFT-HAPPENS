using System.Collections.Generic;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

[DisallowMultipleComponent]
public class Stair : MonoBehaviour
{
    public readonly struct RouteStep
    {
        public readonly Stair Stair;
        public readonly FloorId FromFloor;
        public readonly FloorId ToFloor;
        public readonly Transform EntryLanding;
        public readonly Transform ExitLanding;
        public readonly StairEntry EntryTrigger;

        public RouteStep(Stair stair, FloorId fromFloor, FloorId toFloor, Transform entryLanding, Transform exitLanding, StairEntry entryTrigger)
        {
            Stair = stair;
            FromFloor = fromFloor;
            ToFloor = toFloor;
            EntryLanding = entryLanding;
            ExitLanding = exitLanding;
            EntryTrigger = entryTrigger;
        }
    }

    private static readonly List<Stair> active = new List<Stair>();

    [SerializeField] private Transform landingA;
    [SerializeField] private Transform landingB;

    [Header("Player")]
    [SerializeField] private StairEntry entryA;
    [SerializeField] private StairEntry entryB;
    [SerializeField] private Collider2D playerStairCollider;

    public static IReadOnlyList<Stair> All => active;

    public Transform LandingA => landingA;
    public Transform LandingB => landingB;
    public StairEntry EntryA => entryA;
    public StairEntry EntryB => entryB;
    public bool IsValid => landingA != null && landingB != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => active.Clear();

    private void OnEnable()
    {
        if (!active.Contains(this)) active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    public static bool TryFindRoute(FloorId fromFloor, FloorId toFloor, out List<RouteStep> route)
    {
        route = new List<RouteStep>();
        if (!LocationServices.IsAvailable || !fromFloor.IsValid || !toFloor.IsValid) return false;
        if (fromFloor == toFloor) return true;

        ILocationQuery map = LocationServices.Map;
        var visited = new HashSet<FloorId> { fromFloor };
        var cameFrom = new Dictionary<FloorId, RouteStep>();
        var open = new Queue<FloorId>();
        open.Enqueue(fromFloor);

        while (open.Count > 0 && !visited.Contains(toFloor))
        {
            FloorId current = open.Dequeue();
            for (int i = 0; i < active.Count; i++)
            {
                Stair stair = active[i];
                if (stair == null || !stair.IsValid) continue;

                if (!stair.TryStepFrom(map, current, out RouteStep step) || visited.Contains(step.ToFloor))
                    continue;

                visited.Add(step.ToFloor);
                cameFrom[step.ToFloor] = step;
                open.Enqueue(step.ToFloor);
            }
        }

        if (!visited.Contains(toFloor)) return false;

        for (FloorId cursor = toFloor; cursor != fromFloor; cursor = cameFrom[cursor].FromFloor)
            route.Add(cameFrom[cursor]);

        route.Reverse();
        return true;
    }

    private bool TryStepFrom(ILocationQuery map, FloorId fromFloor, out RouteStep step)
    {
        FloorId floorA = map.FloorNear(landingA.position);
        FloorId floorB = map.FloorNear(landingB.position);

        if (floorA == fromFloor && floorB.IsValid && floorB != fromFloor)
        {
            step = new RouteStep(this, fromFloor, floorB, landingA, landingB, entryA);
            return true;
        }

        if (floorB == fromFloor && floorA.IsValid && floorA != fromFloor)
        {
            step = new RouteStep(this, fromFloor, floorA, landingB, landingA, entryB);
            return true;
        }

        step = default;
        return false;
    }

    public Transform OtherLanding(Transform landing) => landing == landingA ? landingB : landingA;

    public void Enter(StairEntry entry, Collider2D other)
    {
        if (!IsPlayer(other)) return;

        Transform destination = DestinationFrom(entry);
        if (destination == null) return;

        PlayerTeleporter teleporter = other.GetComponentInParent<PlayerTeleporter>();
        if (teleporter == null)
        {
            Debug.LogError($"{name}: no PlayerTeleporter on the collider that entered the stairs.", this);
            return;
        }

        teleporter.Teleport(destination);
    }

    private Transform DestinationFrom(StairEntry entry)
    {
        if (entry == entryA) return landingB;
        return entry == entryB ? landingA : null;
    }

    private bool IsPlayer(Collider2D other) =>
        playerStairCollider != null ? other == playerStairCollider : other.GetComponentInParent<Player>() != null;

    private void OnDrawGizmos()
    {
        if (!IsValid) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(landingA.position, 1f);
        Gizmos.DrawWireSphere(landingB.position, 1f);
        Gizmos.DrawLine(landingA.position, landingB.position);
        DrawEntry(entryA, landingB);
        DrawEntry(entryB, landingA);
    }

    private static void DrawEntry(StairEntry entry, Transform destination)
    {
        if (entry == null) return;

        Gizmos.DrawWireCube(entry.transform.position, Vector3.one * 2f);
        Gizmos.DrawLine(entry.transform.position, destination.position);
    }
}