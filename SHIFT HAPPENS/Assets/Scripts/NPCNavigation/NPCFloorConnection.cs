
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public class NPCFloorConnection : MonoBehaviour
{
    [Header("First Floor")]
    [SerializeField] private Transform pointA;

    [Header("Second Floor")]
    [SerializeField] private Transform pointB;

    [Header("Settings")]
    [SerializeField] private bool bidirectional = true;
    [SerializeField, Min(0.1f)] private float arrivalRadius = 0.65f;

    public FloorId FloorA => FloorOf(pointA);
    public FloorId FloorB => FloorOf(pointB);

    public Transform PointA => pointA;
    public Transform PointB => pointB;

    public bool Bidirectional => bidirectional;
    public float ArrivalRadius => arrivalRadius;

    private static FloorId FloorOf(Transform point) =>
        point != null && LocationServices.IsAvailable ? LocationServices.Map.FloorNear(point.position) : FloorId.None;

    // Obtiene los puntos de entrada y salida
    // según la planta de origen y destino.
    public bool TryGetPoints(
        FloorId currentFloor,
        FloorId targetFloor,
        out Transform entryPoint,
        out Transform exitPoint)
    {
        entryPoint = null;
        exitPoint = null;

        // Trayecto A -> B.
        if (currentFloor == FloorA && targetFloor == FloorB)
        {
            entryPoint = pointA;
            exitPoint = pointB;

            return true;
        }

        // Trayecto B -> A.
        if (bidirectional &&
            currentFloor == FloorB &&
            targetFloor == FloorA)
        {
            entryPoint = pointB;
            exitPoint = pointA;

            return true;
        }

        return false;
    }

    private void OnDrawGizmos()
    {
        if (pointA == null || pointB == null)
            return;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(pointA.position, arrivalRadius);
        Gizmos.DrawWireSphere(pointB.position, arrivalRadius);

        Gizmos.DrawLine(pointA.position, pointB.position);
    }
    public bool TryGetNextFloor(
        FloorId fromFloor,
        out FloorId nextFloor,
        out Transform entryPoint,
        out Transform exitPoint)
    {
        nextFloor = default;
        entryPoint = null;
        exitPoint = null;

        // Dirección A -> B.
        if (fromFloor == FloorA)
        {
            nextFloor = FloorB;
            entryPoint = pointA;
            exitPoint = pointB;

            return entryPoint != null && exitPoint != null;
        }

        // Dirección B -> A.
        if (bidirectional && fromFloor == FloorB)
        {
            nextFloor = FloorA;
            entryPoint = pointB;
            exitPoint = pointA;

            return entryPoint != null && exitPoint != null;
        }

        return false;
    }

}
