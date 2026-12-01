using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RoomShadingDirector : MonoBehaviour, ILockable
{
    [SerializeField] private RoomShadeSettings settings;

    private readonly LockSet locks = new LockSet();

    private Dictionary<LocationArea, IRoomShade> shades = new Dictionary<LocationArea, IRoomShade>();
    private HashSet<IRoomShade> uniqueShades = new HashSet<IRoomShade>();
    private PlayerLocationTracker tracker;
    private PlayerTeleporter teleporter;

    public LockTarget LockTarget => LockTarget.RoomShading;
    public bool IsLocked => locks.IsLocked;

    private LocationInfo CurrentLocation => tracker != null ? tracker.Current : LocationInfo.None;

    public void AddLock(object source)
    {
        locks.Add(source);
        Apply(CurrentLocation, false);
    }

    public void RemoveLock(object source)
    {
        locks.Remove(source);
        Apply(CurrentLocation, false);
    }

    private void OnEnable()
    {
        Lockables.Register(this);
    }

    private void OnDisable()
    {
        Lockables.Unregister(this);
    }

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogWarning("RoomShadingDirector: no RoomShadeSettings assigned, rooms will not be shaded.", this);
            return;
        }

        shades = new RoomShadeBuilder(transform, settings).BuildAll();
        uniqueShades = new HashSet<IRoomShade>(shades.Values);

        tracker = Player.Instance != null ? Player.Instance.LocationTracker : null;
        teleporter = Player.Instance != null ? Player.Instance.Teleporter : null;

        if (tracker != null) tracker.LocationChanged += HandleLocationChanged;
        if (tracker != null && teleporter != null) teleporter.OnTeleported += HandleTeleported;

        Apply(CurrentLocation, true);
    }

    private void OnDestroy()
    {
        if (tracker != null) tracker.LocationChanged -= HandleLocationChanged;
        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
    }

    private void HandleLocationChanged(LocationInfo location)
    {
        Apply(location, false);
    }

    private void HandleTeleported()
    {
        tracker.Refresh();
        Apply(tracker.Current, true);
    }

    private void Apply(LocationInfo location, bool instant)
    {
        IRoomShade litShade = null;
        if (location.Area != null) shades.TryGetValue(location.Area, out litShade);

        foreach (IRoomShade shade in uniqueShades)
        {
            shade.SetLit(IsLocked || shade == litShade, instant);
        }
    }
}
