using System;
using System.Collections.Generic;
using ShiftHappens.Sequences;
using UnityEngine;

// Punto de acceso único al jugador
[RequireComponent(typeof(PlayerMovement), typeof(PlayerTeleporter))]
public class Player : MonoBehaviour, ISnapshotSource
{
    public static Player Instance { get; private set; }

    public PlayerMovement Movement { get; private set; }
    public PlayerTeleporter Teleporter { get; private set; }
    public FlashlightLogic Flashlight { get; private set; }
    public PlayerInteract Interaction { get; private set; }
    public PlayerLocation Location { get; private set; }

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
        Location = GetComponent<PlayerLocation>();
        UIServices.Register(Flashlight != null ? Flashlight.GetComponent<FlashlightBattery>() : null);
    }

    private void OnDestroy()
    {
        if (Flashlight != null) UIServices.Unregister(Flashlight.GetComponent<FlashlightBattery>());
        if (Instance == this) Instance = null;
    }

    private sealed class Snapshot : ISnapshot
    {
        private readonly Player player;
        private readonly Vector2 position;
        private readonly Vector2 facing;
        private readonly Floor floor;
        private readonly List<Zone> rooms;

        public Snapshot(Player player)
        {
            this.player = player;
            position = player.Position;
            facing = player.Movement.Facing;
            floor = player.Location != null ? player.Location.Floor : null;
            rooms = player.Location != null ? new List<Zone>(player.Location.Rooms) : new List<Zone>();
        }

        public void Restore()
        {
            if (player == null) return;

            player.Teleporter.PlaceAt(position);
            player.Movement.Face(facing);
            if (player.Location != null) player.Location.RestoreTo(floor, rooms);
        }
    }
}
