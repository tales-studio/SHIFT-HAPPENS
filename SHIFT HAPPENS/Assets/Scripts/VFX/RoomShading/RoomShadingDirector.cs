using UnityEngine;

[DisallowMultipleComponent]
public class RoomShadingDirector : MonoBehaviour, ILockable
{
    [SerializeField] private RoomShadeSettings settings;

    private readonly LockSet locks = new LockSet();

    private ZoneLayout<IRoomShade> shades;
    private PlayerLocation location;
    private PlayerTeleporter teleporter;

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

        shades = new RoomShadeBuilder(transform, settings).BuildAll();

        location = Player.Instance != null ? Player.Instance.Location : null;
        teleporter = Player.Instance != null ? Player.Instance.Teleporter : null;

        if (location != null) location.Changed += HandleLocationChanged;
        if (teleporter != null) teleporter.OnTeleported += HandleTeleported;

        Apply(true);
    }

    private void OnDestroy()
    {
        if (location != null) location.Changed -= HandleLocationChanged;
        if (teleporter != null) teleporter.OnTeleported -= HandleTeleported;
    }

    private void HandleLocationChanged() => Apply(false);

    private void HandleTeleported() => Apply(true);

    private void Apply(bool instant)
    {
        if (shades == null) return;

        IRoomShade litShade = location != null ? shades.For(location.Floor, location.Room) : null;

        foreach (IRoomShade shade in shades.Units)
        {
            shade.SetLit(IsLocked || shade == litShade, instant);
        }
    }
}
