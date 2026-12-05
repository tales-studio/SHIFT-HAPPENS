using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

[DisallowMultipleComponent]
public class RoomShadingDirector : MonoBehaviour, ILockable
{
    [SerializeField] private RoomShadeSettings settings;

    private readonly LockSet locks = new LockSet();

    private SpaceUnitMap<IRoomShade> shades;
    private SpaceTracker tracker;

    public LockTarget LockTarget => LockTarget.RoomShading;
    public bool IsLocked => locks.IsLocked;

    public void AddLock(object source)
    {
        locks.Add(source);
        Apply(false);
    }

    public void RemoveLock(object source)
    {
        locks.Remove(source);
        Apply(false);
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

        if (!LocationServices.IsAvailable)
        {
            Debug.LogWarning("RoomShadingDirector: no baked locations, rooms will not be shaded.", this);
            return;
        }

        shades = new RoomShadeBuilder(transform, settings).BuildAll(LocationServices.Map);

        tracker = Player.Instance != null ? Player.Instance.Tracker : null;
        if (tracker != null) tracker.Changed += HandleSpaceChanged;

        Apply(true);
    }

    private void OnDestroy()
    {
        if (tracker != null) tracker.Changed -= HandleSpaceChanged;
    }

    private void HandleSpaceChanged(SpaceChange change) => Apply(change.IsJump);

    private void Apply(bool instant)
    {
        if (shades == null) return;

        IRoomShade litShade = tracker != null ? shades.For(tracker.Space) : null;

        foreach (IRoomShade shade in shades.Units)
        {
            shade.SetLit(IsLocked || shade == litShade, instant);
        }
    }
}
