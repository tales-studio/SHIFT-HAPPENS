using System;
using System.Collections.Generic;
using ShiftHappens.Locations.Unity;
using UnityEngine;

[DisallowMultipleComponent]
public class RealityDirector : MonoBehaviour, ILockable
{
    [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;

    private readonly Dictionary<IRealityView, List<RealityRegion>> regionsOfView = new Dictionary<IRealityView, List<RealityRegion>>();
    private readonly Dictionary<IRealityView, List<RealityRegion>> extraRegionsOfView = new Dictionary<IRealityView, List<RealityRegion>>();
    private readonly List<RealityRegion> allRegions = new List<RealityRegion>();
    private readonly LockSet locks = new LockSet();

    private SpaceRegions regions;
    private RealityCamera realityCamera;
    private GameManager game;
    private float nextCheckTime;

    public event Action<RealityRegion> Applied;
    public event Action AllReset;
    public event Action Ticked;

    public RealityCamera RealityCamera => realityCamera;
    public LockTarget LockTarget => LockTarget.Reality;
    public bool IsLocked => locks.IsLocked;

    private static Vector2 PlayerPosition => Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;

    public void AddLock(object source) => locks.Add(source);

    public void RemoveLock(object source) => locks.Remove(source);

    public RealityRegion RegionAt(Vector2 point) => Layout().At(point);

    public RealityRegion RegionAt(Rect bounds, bool preferWalkable = false) => Layout().At(bounds, preferWalkable);

    public IReadOnlyList<RealityRegion> RegionsOnFloorAt(Vector2 point) => Layout().OnFloorAt(point);

    public void Request(RealityRegion region, RealityLayer layer) => region?.SetTarget(layer);

    public void ResetAll()
    {
        foreach (RealityRegion region in AllRegions())
        {
            region.SetTarget(RealityLayer.Normal);
        }

        AllReset?.Invoke();
    }

    public void AddRegion(RealityRegion region, IEnumerable<IRealityView> views)
    {
        AllRegions().Add(region);

        foreach (IRealityView view in views)
        {
            ExtraRegionsOf(view).Add(region);
            if (!regionsOfView.TryGetValue(view, out List<RealityRegion> joined)) continue;

            region.Add(view);
            joined.Add(region);
        }
    }

    public void ApplyAllNow()
    {
        foreach (RealityRegion region in AllRegions())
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
    }

    private void OnDestroy()
    {
        RealityViews.Added -= Assign;
        RealityViews.Removed -= Unassign;

        if (game != null) game.OnPhaseChanged -= HandlePhaseChanged;
    }

    private SpaceRegions Layout()
    {
        if (regions != null) return regions;
        if (!LocationServices.IsAvailable) return new SpaceRegions(null);

        regions = new SpaceRegions(LocationServices.Map);
        allRegions.AddRange(regions.All);
        return regions;
    }

    private List<RealityRegion> AllRegions()
    {
        Layout();
        return allRegions;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Normal || phase == GamePhase.Tutorial) ResetAll();
    }

    private void Update()
    {
        if (realityCamera == null || Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + checkInterval;
        Ticked?.Invoke();
        ApplyHiddenTargets();
    }

    private void ApplyHiddenTargets()
    {
        foreach (RealityRegion region in AllRegions())
        {
            if (region.IsPending && realityCamera.IsHidden(region))
            {
                Apply(region);
                return;
            }
        }
    }

    private void Apply(RealityRegion region)
    {
        region.ApplyTarget();
        Applied?.Invoke(region);
    }

    private void Assign(IRealityView view)
    {
        List<RealityRegion> joined = new List<RealityRegion>();

        RealityRegion room = ResolveRoom(view);
        if (room != null) joined.Add(room);
        if (extraRegionsOfView.TryGetValue(view, out List<RealityRegion> extra)) joined.AddRange(extra);
        if (joined.Count == 0) return;

        foreach (RealityRegion region in joined)
        {
            region.Add(view);
        }

        regionsOfView[view] = joined;
    }

    private RealityRegion ResolveRoom(IRealityView view)
    {
        if (view is TilemapRoomView tilemapView) return tilemapView.Region;

        SquizoSprite sprite = FindSprite(view);
        if (sprite == null) return RegionAt(view.Position);

        bool solid = sprite.HasSolidCollider();
        Vector2 shift = solid ? new Vector2(sprite.VisibleOffsetX(), 0f) : Vector2.zero;
        Rect bounds = sprite.WorldBounds();
        bounds.position += shift;
        return Layout().At(sprite.Position + shift, bounds, solid);
    }

    private static SquizoSprite FindSprite(IRealityView view)
    {
        if (view is SquizoSprite spriteView) return spriteView;
        if (!(view is Component component)) return null;

        SquizoSprite parentSprite = component.GetComponentInParent<SquizoSprite>();
        if (parentSprite != null) return parentSprite;

        TaskLogic task = component.GetComponentInParent<TaskLogic>();
        return task != null ? task.GetComponentInChildren<SquizoSprite>(true) : null;
    }

    private void Unassign(IRealityView view)
    {
        if (!regionsOfView.TryGetValue(view, out List<RealityRegion> joined)) return;

        foreach (RealityRegion region in joined)
        {
            region.Remove(view);
        }

        regionsOfView.Remove(view);
    }

    private List<RealityRegion> ExtraRegionsOf(IRealityView view)
    {
        if (!extraRegionsOfView.TryGetValue(view, out List<RealityRegion> extra))
        {
            extra = new List<RealityRegion>();
            extraRegionsOfView[view] = extra;
        }

        return extra;
    }

    [ContextMenu("Make Player Room Squizo")]
    private void MakePlayerRoomSquizo() => RegionAt(PlayerPosition)?.SetLayerNow(RealityLayer.Squizo);

    [ContextMenu("Make Player Room Normal")]
    private void MakePlayerRoomNormal() => RegionAt(PlayerPosition)?.SetLayerNow(RealityLayer.Normal);

    [ContextMenu("Make Everything Normal")]
    private void MakeEverythingNormal()
    {
        foreach (RealityRegion region in AllRegions())
        {
            region.SetLayerNow(RealityLayer.Normal);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (regions == null) return;

        foreach (RealityRegion region in allRegions)
        {
            Gizmos.color = GizmoColor(region);

            foreach (Rect shape in region.Shapes)
            {
                Gizmos.DrawWireCube(shape.center, shape.size);
            }

#if UNITY_EDITOR
            if (region.Shapes.Count > 0) UnityEditor.Handles.Label(region.Shapes[0].center, region.Name);
#endif
        }
    }

    private static Color GizmoColor(RealityRegion region)
    {
        if (region.IsPending) return new Color(1f, 0.85f, 0.2f);
        return region.Layer == RealityLayer.Squizo ? new Color(0.8f, 0.2f, 1f) : new Color(0.2f, 1f, 0.4f);
    }
}
