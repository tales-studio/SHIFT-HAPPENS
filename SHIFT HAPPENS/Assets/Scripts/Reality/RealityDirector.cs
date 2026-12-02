using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RealityDirector : MonoBehaviour, ILockable
{
    [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;

    private readonly Dictionary<IRealityView, RealityRegion> regionOfView = new Dictionary<IRealityView, RealityRegion>();
    private readonly LockSet locks = new LockSet();

    private ZoneRegions regions;
    private RealityCamera realityCamera;
    private GameManager game;
    private float nextCheckTime;

    public event Action<RealityRegion> Applied;
    public event Action AllReset;

    public IEnumerable<RealityRegion> Regions => Layout().All;
    public RealityCamera RealityCamera => realityCamera;
    public LockTarget LockTarget => LockTarget.Reality;
    public bool IsLocked => locks.IsLocked;

    private static Vector2 PlayerPosition => Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;

    public void AddLock(object source) => locks.Add(source);

    public void RemoveLock(object source) => locks.Remove(source);

    public RealityRegion RegionAt(Vector2 point) => Layout().At(point);

    public IReadOnlyList<RealityRegion> RegionsOnFloorAt(Vector2 point) => Layout().OnFloorAt(point);

    public void Request(RealityRegion region, RealityLayer layer) => region?.SetTarget(layer);

    public void ResetAll()
    {
        foreach (RealityRegion region in Layout().All)
        {
            region.SetTarget(RealityLayer.Normal);
        }

        AllReset?.Invoke();
    }

    public void ApplyAllNow()
    {
        foreach (RealityRegion region in Layout().All)
        {
            if (region.IsPending) Apply(region);
        }
    }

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
        realityCamera = GetComponent<RealityCamera>();
        if (realityCamera == null) Debug.LogWarning("RealityDirector: no RealityCamera on this object, rooms will never change.", this);
    }

    private void Start()
    {
        foreach (IRealityView view in RealityViews.All)
        {
            Assign(view);
        }

        RealityViews.Added += Assign;
        RealityViews.Removed += Unassign;

        game = GameManager.Instance;
        if (game == null) return;

        game.OnPhaseChanged += HandlePhaseChanged;
        LockDuringTutorial(game.CurrentPhase);
    }

    private void OnDestroy()
    {
        RealityViews.Added -= Assign;
        RealityViews.Removed -= Unassign;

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
        if (phase == GamePhase.Normal || phase == GamePhase.Tutorial) ResetAll();
    }

    private void LockDuringTutorial(GamePhase phase)
    {
        if (phase == GamePhase.Tutorial) AddLock(game);
        else RemoveLock(game);
    }

    private void Update()
    {
        if (realityCamera == null || Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + checkInterval;
        ApplyHiddenTargets();
    }

    private void ApplyHiddenTargets()
    {
        foreach (RealityRegion region in Layout().All)
        {
            if (region.IsPending && realityCamera.IsHidden(region)) Apply(region);
        }
    }

    private void Apply(RealityRegion region)
    {
        region.ApplyTarget();
        Applied?.Invoke(region);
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
    private void MakePlayerRoomSquizo() => RegionAt(PlayerPosition)?.SetLayerNow(RealityLayer.Squizo);

    [ContextMenu("Make Player Room Normal")]
    private void MakePlayerRoomNormal() => RegionAt(PlayerPosition)?.SetLayerNow(RealityLayer.Normal);

    [ContextMenu("Make Everything Normal")]
    private void MakeEverythingNormal()
    {
        foreach (RealityRegion region in Layout().All)
        {
            region.SetLayerNow(RealityLayer.Normal);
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

    private static Color GizmoColor(RealityRegion region)
    {
        if (region.IsPending) return new Color(1f, 0.85f, 0.2f);
        return region.Layer == RealityLayer.Squizo ? new Color(0.8f, 0.2f, 1f) : new Color(0.2f, 1f, 0.4f);
    }
}
