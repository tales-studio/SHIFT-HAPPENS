using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RealityDirector : MonoBehaviour, ILockable
{
    [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;
    [SerializeField, Min(0f)] private float rollCooldown = 10f;

    private readonly Dictionary<IRealityView, RealityRegion> regionOfView = new Dictionary<IRealityView, RealityRegion>();
    private readonly Dictionary<RealityRegion, float> nextRollTime = new Dictionary<RealityRegion, float>();
    private readonly HashSet<RealityRegion> lockedRegions = new HashSet<RealityRegion>();
    private readonly LockSet locks = new LockSet();

    private ZoneRegions regions;
    private IRealityObserver observer;
    private IRealityPolicy policy;
    private PlayerTeleporter teleporter;
    private GameManager game;
    private float nextCheckTime;

    public IEnumerable<RealityRegion> Regions => Layout().All;
    public LockTarget LockTarget => LockTarget.Reality;
    public bool IsLocked => locks.IsLocked;

    private static Vector2 PlayerPosition => Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;

    public void AddLock(object source) => locks.Add(source);

    public void RemoveLock(object source) => locks.Remove(source);

    public RealityRegion RegionAt(Vector2 point) => Layout().At(point);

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

    private ZoneRegions Layout()
    {
        if (regions == null) regions = new ZoneRegions();
        return regions;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        LockDuringTutorial(phase);
        if (phase == GamePhase.Normal || phase == GamePhase.Tutorial) ResetHiddenRegions();
    }

    private void LockDuringTutorial(GamePhase phase)
    {
        if (phase == GamePhase.Tutorial) AddLock(game);
        else RemoveLock(game);
    }

    private void ResetHiddenRegions()
    {
        Rect lockRect = observer != null ? observer.LockRect : Rect.zero;

        foreach (RealityRegion region in Layout().All)
        {
            if (lockRect == Rect.zero || !region.Touches(lockRect)) region.SetLayer(RealityLayer.Normal);
        }
    }

    private void HandleTeleported()
    {
        if (!teleporter.IsTeleporting || policy == null || IsLocked) return;

        foreach (RealityRegion region in Layout().OnFloorAt(PlayerPosition))
        {
            TryRoll(region);
            lockedRegions.Remove(region);
        }
    }

    private void Update()
    {
        if (observer == null || policy == null || IsLocked || Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + checkInterval;
        CheckRegions();
    }

    private void CheckRegions()
    {
        Rect lockRect = observer.LockRect;
        if (lockRect == Rect.zero) return;

        foreach (RealityRegion region in Layout().All)
        {
            CheckRegion(region, lockRect);
        }
    }

    private void CheckRegion(RealityRegion region, Rect lockRect)
    {
        bool isLocked = region.Touches(lockRect);
        bool wasLocked = lockedRegions.Contains(region);

        if (isLocked) lockedRegions.Add(region);
        else lockedRegions.Remove(region);

        if (wasLocked && !isLocked) TryRoll(region);
    }

    private void TryRoll(RealityRegion region)
    {
        if (nextRollTime.TryGetValue(region, out float readyAt) && Time.time < readyAt) return;

        region.SetLayer(policy.DecideRoom(region));
        nextRollTime[region] = Time.time + rollCooldown;
    }

    private void Assign(IRealityView view)
    {
        RealityRegion region = RegionAt(view.Position);
        if (region == null) return;

        region.Add(view);
        regionOfView[view] = region;
    }

    private void Unassign(IRealityView view)
    {
        if (!regionOfView.TryGetValue(view, out RealityRegion region)) return;

        region.Remove(view);
        regionOfView.Remove(view);
    }

    [ContextMenu("Make Player Room Squizo")]
    private void MakePlayerRoomSquizo() => RegionAt(PlayerPosition)?.SetLayer(RealityLayer.Squizo);

    [ContextMenu("Make Player Room Normal")]
    private void MakePlayerRoomNormal() => RegionAt(PlayerPosition)?.SetLayer(RealityLayer.Normal);

    [ContextMenu("Make Everything Normal")]
    private void MakeEverythingNormal()
    {
        foreach (RealityRegion region in Layout().All)
        {
            region.SetLayer(RealityLayer.Normal);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (regions == null) return;

        foreach (RealityRegion region in regions.All)
        {
            Gizmos.color = GizmoColor(region);

            foreach (Rect shape in region.Shapes)
            {
                Gizmos.DrawWireCube(shape.center, shape.size);
            }
        }
    }

    private Color GizmoColor(RealityRegion region)
    {
        Color color = region.Layer == RealityLayer.Squizo ? new Color(0.8f, 0.2f, 1f) : new Color(0.2f, 1f, 0.4f);
        color.a = lockedRegions.Contains(region) ? 1f : 0.35f;
        return color;
    }
}
