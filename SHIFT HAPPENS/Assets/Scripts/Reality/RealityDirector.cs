using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RealityDirector : MonoBehaviour, ILockable
{
    [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;
    [SerializeField, Min(0f)] private float rollCooldown = 10f;

    private readonly Dictionary<IRealityView, RealityRoom> roomOfView = new Dictionary<IRealityView, RealityRoom>();
    private readonly Dictionary<RealityRoom, float> nextRollTime = new Dictionary<RealityRoom, float>();
    private readonly HashSet<RealityRoom> lockedRooms = new HashSet<RealityRoom>();
    private readonly LockSet locks = new LockSet();

    private Dictionary<LocationArea, RealityRoom> rooms = new Dictionary<LocationArea, RealityRoom>();
    private HashSet<RealityRoom> uniqueRooms = new HashSet<RealityRoom>();
    private IRealityObserver observer;
    private IRealityPolicy policy;
    private PlayerTeleporter teleporter;
    private GameManager game;
    private BuildingFloor playerFloor;
    private float nextCheckTime;

    public IEnumerable<RealityRoom> Rooms => uniqueRooms;
    public LockTarget LockTarget => LockTarget.Reality;
    public bool IsLocked => locks.IsLocked;

    public void AddLock(object source) => locks.Add(source);

    public void RemoveLock(object source) => locks.Remove(source);

    private void OnEnable()
    {
        Lockables.Register(this);
    }

    private void OnDisable()
    {
        Lockables.Unregister(this);
    }

    private void Awake()
    {
        observer = GetComponent<IRealityObserver>();
        policy = GetComponent<IRealityPolicy>();

        if (observer == null) Debug.LogWarning("RealityDirector: no IRealityObserver on this object, rooms will not change on their own.", this);
        if (policy == null) Debug.LogWarning("RealityDirector: no IRealityPolicy on this object, rooms will not change on their own.", this);
    }

    private void Start()
    {
        rooms = new RealityRoomBuilder().BuildAll();
        uniqueRooms = new HashSet<RealityRoom>(rooms.Values);

        foreach (IRealityView view in RealityViews.All)
        {
            Assign(view);
        }

        RealityViews.Added += Assign;
        RealityViews.Removed += Unassign;

        teleporter = Player.Instance != null ? Player.Instance.Teleporter : null;
        if (teleporter != null) teleporter.OnTeleported += HandleTeleported;

        game = GameManager.Instance;
        if (game == null) return;

        game.OnPhaseChanged += HandlePhaseChanged;
        LockDuringTutorial(game.CurrentPhase);
    }

    private void OnDestroy()
    {
        RealityViews.Added -= Assign;
        RealityViews.Removed -= Unassign;

        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
        if (game != null) game.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        LockDuringTutorial(phase);
        if (phase == GamePhase.Normal || phase == GamePhase.Tutorial) ResetHiddenRooms();
    }

    private void LockDuringTutorial(GamePhase phase)
    {
        if (phase == GamePhase.Tutorial) AddLock(game);
        else RemoveLock(game);
    }

    private void ResetHiddenRooms()
    {
        Rect lockRect = observer != null ? observer.LockRect : Rect.zero;

        foreach (RealityRoom room in uniqueRooms)
        {
            if (lockRect == Rect.zero || !room.Touches(lockRect)) room.SetLayer(RealityLayer.Normal);
        }
    }

    private void HandleTeleported()
    {
        if (!teleporter.IsTeleporting || policy == null || IsLocked) return;

        Player.Instance.LocationTracker.Refresh();
        UpdatePlayerFloor();
        RerollFloor(playerFloor);
    }

    private void RerollFloor(BuildingFloor floor)
    {
        foreach (RealityRoom room in uniqueRooms)
        {
            if (room.Floor == floor)
            {
                TryRoll(room);
                lockedRooms.Remove(room);
            }
        }
    }

    private void Update()
    {
        if (observer == null || policy == null || IsLocked || Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + checkInterval;
        CheckRooms();
    }

    private void CheckRooms()
    {
        Rect lockRect = observer.LockRect;
        if (lockRect == Rect.zero) return;

        UpdatePlayerFloor();

        foreach (RealityRoom room in uniqueRooms)
        {
            if (room.Floor == playerFloor) CheckRoom(room, lockRect);
        }
    }

    private void CheckRoom(RealityRoom room, Rect lockRect)
    {
        bool isLocked = room.Touches(lockRect);
        bool wasLocked = lockedRooms.Contains(room);

        if (isLocked) lockedRooms.Add(room);
        else lockedRooms.Remove(room);

        if (wasLocked && !isLocked) TryRoll(room);
    }

    private void TryRoll(RealityRoom room)
    {
        if (nextRollTime.TryGetValue(room, out float readyAt) && Time.time < readyAt) return;

        room.SetLayer(policy.DecideRoom(room));
        nextRollTime[room] = Time.time + rollCooldown;
    }

    private void UpdatePlayerFloor()
    {
        LocationInfo location = Player.Instance != null ? Player.Instance.LocationTracker.Current : LocationInfo.None;
        if (location.HasArea) playerFloor = location.Floor;
    }

    public RealityRoom RoomAt(Vector2 point)
    {
        LocationArea area = LocationArea.At(point);
        return area != null && rooms.TryGetValue(area, out RealityRoom room) ? room : null;
    }

    private void Assign(IRealityView view)
    {
        RealityRoom room = RoomAt(view.Position);
        if (room == null) return;

        room.Add(view);
        roomOfView[view] = room;
    }

    private void Unassign(IRealityView view)
    {
        if (!roomOfView.TryGetValue(view, out RealityRoom room)) return;

        room.Remove(view);
        roomOfView.Remove(view);
    }

    private RealityRoom PlayerRoom()
    {
        LocationArea area = Player.Instance != null ? Player.Instance.LocationTracker.Current.Area : null;
        return area != null && rooms.TryGetValue(area, out RealityRoom room) ? room : null;
    }

    [ContextMenu("Make Player Room Squizo")]
    private void MakePlayerRoomSquizo() => PlayerRoom()?.SetLayer(RealityLayer.Squizo);

    [ContextMenu("Make Player Room Normal")]
    private void MakePlayerRoomNormal() => PlayerRoom()?.SetLayer(RealityLayer.Normal);

    [ContextMenu("Make Everything Normal")]
    private void MakeEverythingNormal()
    {
        foreach (RealityRoom room in uniqueRooms)
        {
            room.SetLayer(RealityLayer.Normal);
        }
    }

    private void OnDrawGizmosSelected()
    {
        foreach (RealityRoom room in uniqueRooms)
        {
            Gizmos.color = GizmoColor(room);

            foreach (Rect shape in room.Shapes)
            {
                Gizmos.DrawWireCube(shape.center, shape.size);
            }
        }
    }

    private Color GizmoColor(RealityRoom room)
    {
        Color color = room.Layer == RealityLayer.Squizo ? new Color(0.8f, 0.2f, 1f) : new Color(0.2f, 1f, 0.4f);
        color.a = lockedRooms.Contains(room) ? 1f : 0.35f;
        return color;
    }
}
