using System;
using ShiftHappens.Locations.Unity;
using ShiftHappens.Sequences;
using UnityEngine;

// Punto de acceso único al jugador
[RequireComponent(typeof(PlayerMovement), typeof(PlayerTeleporter))]
public class Player : MonoBehaviour, ISnapshotSource, ILocationTrackerSource
{
    public static Player Instance { get; private set; }

    public PlayerMovement Movement { get; private set; }
    public PlayerTeleporter Teleporter { get; private set; }
    public FlashlightLogic Flashlight { get; private set; }
    public PlayerInteract Interaction { get; private set; }
    public SpaceTracker Tracker { get; private set; }

    // Percepciones del jugador
    public Vector3 Position => transform.position;
    public bool IsSneaking => Movement.IsSneaking;
    public bool IsMoving => Movement.IsMoving;

    // Percepción push "Escondido en la taquilla"
    public bool IsHidden { get; private set; }
    public event Action<bool> OnHiddenChanged;

    private object hiddenBy; // la taquilla que lo esconde

    // Solo puede sacarlo la misma taquilla que lo escondió
    public void SetHidden(bool hidden, object source)
    {
        if (!hidden && hiddenBy != source) return;
        hiddenBy = hidden ? source : null;

        if (IsHidden == hidden) return;
        IsHidden = hidden;
        OnHiddenChanged?.Invoke(hidden);
    }

    public ISnapshot Capture() => new Snapshot(this);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Movement = GetComponent<PlayerMovement>();
        Teleporter = GetComponent<PlayerTeleporter>();
        Flashlight = GetComponentInChildren<FlashlightLogic>(true);
        Interaction = GetComponentInChildren<PlayerInteract>(true);
        Tracker = GetComponent<SpaceTracker>();
        UIServices.Register((ILocationTrackerSource)this);
        UIServices.Register(Flashlight != null ? Flashlight.GetComponent<FlashlightBattery>() : null);
    }

    private void OnDestroy()
    {
        UIServices.Unregister(this);
        if (Flashlight != null) UIServices.Unregister(Flashlight.GetComponent<FlashlightBattery>());
        if (Instance == this) Instance = null;
    }

    private sealed class Snapshot : ISnapshot
    {
        private readonly Player player;
        private readonly Vector2 position;
        private readonly Vector2 facing;

        public Snapshot(Player player)
        {
            this.player = player;
            position = player.Position;
            facing = player.Movement.Facing;
        }

        public void Restore()
        {
            if (player == null) return;

            player.Teleporter.PlaceAt(position);
            player.Movement.Face(facing);
        }
    }
}
