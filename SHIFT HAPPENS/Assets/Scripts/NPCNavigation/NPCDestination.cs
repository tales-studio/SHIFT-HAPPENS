
using System.Collections.Generic;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public class NPCDestination : MonoBehaviour
{
    [Header("Destination Information")]
    [SerializeField] private string displayName;
    [SerializeField] private NPCSpotKind spotKind;
    [SerializeField] private RoomType roomTypeOverride;

    [Header("Destination Slots")]
    [SerializeField] private Transform[] slots;

    // Cada NPC tiene reservada una posición concreta.
    private readonly Dictionary<GameObject, Transform> reservations =
        new Dictionary<GameObject, Transform>();

    private TaskLogic task;
    private bool taskSearched;

    public TaskLogic Task
    {
        get
        {
            if (!taskSearched)
            {
                task = GetComponent<TaskLogic>();
                taskSearched = true;
            }
            return task;
        }
    }

    public bool IsBlockedByTask => Task != null && Task.isActive;

    // NUEVO: caché de la tarea de cada slot
    private readonly Dictionary<Transform, TaskLogic> slotTasks =
        new Dictionary<Transform, TaskLogic>();

    // Tarea de un slot: la del propio slot o, si no tiene, la del destino (compartida).
    public TaskLogic GetTaskForSlot(Transform slot)
    {
        if (slot == null || slot == transform)
            return Task;

        if (!slotTasks.TryGetValue(slot, out TaskLogic slotTask))
        {
            slotTask = slot.GetComponentInParent<TaskLogic>(true);
            slotTasks[slot] = slotTask;
        }

        return slotTask != null ? slotTask : Task;
    }

    // Un slot está bloqueado si su tarea (o la compartida) está activa.
    private bool IsSlotBlocked(Transform slot)
    {
        TaskLogic slotTask = GetTaskForSlot(slot);
        return slotTask != null && slotTask.isActive;
    }

    public string DisplayName => displayName;
    public NPCSpotKind SpotKind => spotKind;
    public FloorId Floor => LocationServices.IsAvailable ? LocationServices.Map.FloorNear(Position) : FloorId.None;
    public string RoomTypeId => roomTypeOverride != null ? roomTypeOverride.Id : RoomTypeFromMap();

    public bool Matches(NPCDestinationTarget target)
    {
        if (target.Spot != spotKind) return false;
        return target.Spot != NPCSpotKind.Room || target.RoomTypeId == RoomTypeId;
    }

    private string RoomTypeFromMap()
    {
        if (!LocationServices.IsAvailable) return string.Empty;

        ILocationQuery map = LocationServices.Map;
        LocationSpace room = map.Get(map.RootOf(map.SpaceNear(Position)));
        return room != null ? room.Label.TypeId : string.Empty;
    }

    // Posición de referencia del destino (primer slot válido, o el propio transform).
    public Vector3 Position => GetAnchorSlot().position;

    private Transform GetAnchorSlot()
    {
        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null) return slots[i];
            }
        }
        return transform;
    }

    public int CurrentOccupants
    {
        get
        {
            CleanReservations();
            return reservations.Count;
        }
    }

    public int Capacity => GetSlotCount();

    public bool IsAvailable
    {
        get
        {
            CleanReservations();

            for (int i = 0; i < GetSlotCount(); i++)
            {
                Transform slot = GetSlot(i);

                if (slot != null && !IsSlotReserved(slot) && !IsSlotBlocked(slot))
                    return true;
            }

            return false;
        }
    }

    private int GetSlotCount()
    {
        // Si no configuramos slots, utilizamos el propio destino
        // como una única posición de ocupación.
        return slots == null || slots.Length == 0
            ? 1
            : slots.Length;
    }

    private Transform GetSlot(int index)
    {
        if (slots == null || slots.Length == 0)
            return index == 0 ? transform : null;

        return slots[index];
    }

    private bool IsSlotReserved(Transform slot)
    {
        foreach (Transform reservedSlot in reservations.Values)
        {
            if (reservedSlot == slot)
                return true;
        }

        return false;
    }

    public bool CanReserve(GameObject requester)
    {
        return GetAvailableSlot(requester) != null;
    }

    // Intenta reservar una posición concreta.
    public bool TryReserve(
    GameObject requester,
    out Transform reservedSlot)
    {
        reservedSlot = GetAvailableSlot(requester);

        if (reservedSlot == null)
            return false;

        // Si ya estaba reservado, no duplicamos la reserva.
        if (reservations.ContainsKey(requester))
            return true;

        reservations.Add(requester, reservedSlot);

        Debug.Log(
            requester.name + " ha reservado " +
            reservedSlot.name + " en " + displayName
        );

        return true;
    }

    // Mantenemos esta sobrecarga para compatibilidad
    // con las llamadas antiguas.
    public bool TryReserve(GameObject requester)
    {
        return TryReserve(requester, out _);
    }

    public Transform GetReservedSlot(GameObject requester)
    {
        if (requester == null)
            return null;

        return reservations.TryGetValue(requester, out Transform slot)
            ? slot
            : null;
    }

    public void Release(GameObject requester)
    {
        if (requester == null)
            return;

        if (reservations.Remove(requester))
        {
            Debug.Log(
                requester.name + " ha liberado una posición en " +
                displayName
            );
        }
    }

    private void CleanReservations()
    {
        List<GameObject> toRemove = new List<GameObject>();

        foreach (KeyValuePair<GameObject, Transform> reservation
                 in reservations)
        {
            if (reservation.Key == null || reservation.Value == null)
            {
                toRemove.Add(reservation.Key);
            }
        }

        foreach (GameObject requester in toRemove)
        {
            reservations.Remove(requester);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(transform.position, 0.2f);

        if (slots == null || slots.Length == 0)
            return;

        Gizmos.color = Color.green;

        foreach (Transform slot in slots)
        {
            if (slot != null)
            {
                Gizmos.DrawWireSphere(slot.position, 0.18f);
            }
        }
    }

    public Transform GetAvailableSlot(GameObject requester)
    {
        if (requester == null)
            return null;

        CleanReservations();

        // Si ya tiene una posición reservada, devolvemos esa.
        if (reservations.TryGetValue(
            requester,
            out Transform reservedSlot))
        {
            return reservedSlot;
        }

        // Buscamos una posición libre.
        for (int i = 0; i < GetSlotCount(); i++)
        {
            Transform slot = GetSlot(i);

            if (slot != null && !IsSlotReserved(slot) && !IsSlotBlocked(slot))
                return slot;
        }

        return null;
    }
}
