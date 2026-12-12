
using System;
using System.Collections.Generic;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;

[RequireComponent(typeof(NPCNavigation))]
public class NPCFloorNavigator : MonoBehaviour
{
    private class FloorRouteStep
    {
        public FloorId FromFloor;
        public FloorId ToFloor;

        public Transform EntryPoint;
        public Transform ExitPoint;
        public float ArrivalRadius;
    }

    [Header("Stairs")]
    [SerializeField, Min(0.1f)] private float stairArrivalRadius = 0.65f;
    [SerializeField] private bool respectLockedDoors;
    [SerializeField] private bool debugLogs = false;

    private NPCNavigation navigation;

    private NPCDestination currentDestination;

    private Transform currentDestinationSlot;

    private List<FloorRouteStep> activeRoute =
        new List<FloorRouteStep>();

    private int activeStepIndex;

    private bool followingFloorRoute;


    public FloorId CurrentFloor => LocationServices.IsAvailable ? LocationServices.Map.FloorNear(transform.position) : FloorId.None;

    public NPCDestination CurrentDestination => currentDestination;

    public Transform CurrentDestinationSlot => currentDestinationSlot;

    public bool IsMoving =>
        navigation != null &&
        (navigation.IsMoving || followingFloorRoute);

    // Eventos de movimiento.
    public event Action<NPCDestination> OnMovementStarted;
    public event Action<NPCDestination> OnDestinationReached;
    public event Action<NPCDestination> OnMovementFailed;
    public event Action<NPCDestination> OnMovementCancelled;

    // Evento que informa del cambio de planta.
    public event Action<FloorId, FloorId> OnFloorChanged;



    private void Awake()
    {
        navigation = GetComponent<NPCNavigation>();
    }

    private void OnEnable()
    {
        if (navigation != null)
        {
            navigation.OnDestinationReached += HandleDestinationReached;
            navigation.OnPathFailed += FailCurrentTrip;
        }
    }

    private void OnDisable()
    {
        if (navigation != null)
        {
            navigation.OnDestinationReached -= HandleDestinationReached;
            navigation.OnPathFailed -= FailCurrentTrip;
        }

        // Detenemos cualquier desplazamiento y liberamos
        // las reservas del NPC.
        CancelCurrentTrip();
    }


    // Comprueba si existe una ruta completa hasta el destino.
    public bool CanReachDestination(NPCDestination destination)
    {
        if (destination == null || followingFloorRoute)
            return false;

        if (!TryBuildRoute(destination.Position, out List<FloorRouteStep> route))
            return false;

        if (route.Count == 0)
            return navigation.CanReach(destination.Position);

        return CanTraverseRoute(route, destination.Position);
    }

    // Solicita desplazarse hasta un destino.
    public bool MoveToDestination(NPCDestination destination)
    {
        if (destination == null)
            return false;

        // Cancelamos cualquier viaje anterior.
        if (IsMoving || currentDestination != null)
        {
            CancelCurrentTrip();
        }

        // Primero reservamos una posición concreta.
        if (!destination.TryReserve(
            gameObject,
            out Transform reservedSlot))
        {
            Debug.LogWarning(
                name + ": No quedan posiciones libres en " +
                destination.DisplayName
            );

            OnMovementFailed?.Invoke(destination);
            return false;
        }

        // La posición objetivo es el slot, no el centro del destino.
        Vector3 targetPosition = reservedSlot.position;

        if (!TryBuildRoute(targetPosition, out List<FloorRouteStep> route))
        {
            destination.Release(gameObject);
            OnMovementFailed?.Invoke(destination);
            return false;
        }

        bool sameFloor = route.Count == 0;

        // Comprobamos si necesitamos cambiar de planta.
        if (!sameFloor)
        {
            if (!CanTraverseRoute(route, targetPosition))
            {
                destination.Release(gameObject);
                OnMovementFailed?.Invoke(destination);
                return false;
            }
        }
        else if (!navigation.CanReach(targetPosition))
        {
            destination.Release(gameObject);
            OnMovementFailed?.Invoke(destination);
            return false;
        }

        bool movementStarted;

        // Destino en la misma planta.
        if (sameFloor)
        {
            movementStarted = navigation.MoveTo(targetPosition);
        }
        else
        {
            // Destino en otra planta.
            activeRoute = route;
            activeStepIndex = 0;
            followingFloorRoute = true;

            movementStarted = navigation.MoveTo(
                activeRoute[0].EntryPoint.position,
                activeRoute[0].ArrivalRadius
            );

            if (!movementStarted)
                ClearRoute();
        }

        if (!movementStarted)
        {
            destination.Release(gameObject);
            OnMovementFailed?.Invoke(destination);
            return false;
        }

        currentDestination = destination;
        currentDestinationSlot = reservedSlot;

        if (debugLogs)
        {
            Debug.Log(
                name + ": Reservado " + reservedSlot.name +
                " en " + destination.DisplayName
            );
        }

        OnMovementStarted?.Invoke(destination);

        return true;
    }



    private bool TryBuildRoute(Vector3 targetPosition, out List<FloorRouteStep> route)
    {
        route = new List<FloorRouteStep>();
        if (!LocationServices.IsAvailable) return false;

        ILocationQuery map = LocationServices.Map;
        SpaceId start = map.SpaceNear(transform.position);
        SpaceId target = map.SpaceNear(targetPosition);
        if (!start.IsValid || !target.IsValid)
            return map.FloorNear(transform.position) == map.FloorNear(targetPosition);

        var router = new SpaceRouter(map);
        if (!router.TryFindRoute(start, target, CanUse, out List<int> connections))
        {
            Debug.LogWarning(name + ": No hay ruta de " + map.Get(start).Name + " a " + map.Get(target).Name + ".");
            return false;
        }

        for (int i = 0; i < connections.Count; i++)
        {
            Connection connection = map.Connections[connections[i]];
            if (connection.Kind == ConnectionKind.Stair) route.Add(StairStep(map, router.SideBefore(start, connections, i), connections[i], connection));
        }
        return route.TrueForAll(step => step.EntryPoint != null && step.ExitPoint != null);
    }

    private bool CanUse(int index, Connection connection) => !respectLockedDoors || LocationConnections.CanPass(index, connection);

    private FloorRouteStep StairStep(ILocationQuery map, SpaceId side, int index, Connection connection)
    {
        SpaceId other = connection.Other(side);
        return new FloorRouteStep
        {
            FromFloor = map.Get(side).Floor,
            ToFloor = map.Get(other).Floor,
            EntryPoint = LocationConnections.LandingOn(index, side),
            ExitPoint = LocationConnections.LandingOn(index, other),
            ArrivalRadius = stairArrivalRadius
        };
    }

    // Comprueba que todos los tramos de la ruta sean transitables.
    private bool CanTraverseRoute(
        List<FloorRouteStep> route,
        Vector3 finalDestination)
    {
        Vector3 segmentStart = transform.position;

        foreach (FloorRouteStep step in route)
        {
            if (step.EntryPoint == null || step.ExitPoint == null)
                return false;

            // Comprueba el trayecto hasta la siguiente escalera.
            if (!navigation.CanReachFrom(
                segmentStart,
                step.EntryPoint.position))
            {
                return false;
            }

            // El siguiente tramo comienza tras el teletransporte.
            segmentStart = step.ExitPoint.position;
        }

        // Comprueba el último trayecto hasta el destino definitivo.
        return navigation.CanReachFrom(
            segmentStart,
            finalDestination
        );
    }

    // Se ejecuta cuando NPCNavigation informa de que ha llegado.
    private void HandleDestinationReached()
    {
        if (followingFloorRoute)
        {
            ExecuteNextTransition();
            return;
        }

        // Llegada al destino definitivo.
        if (currentDestination != null)
        {
            if (debugLogs)
            {
                Debug.Log(
                    name + ": Ha llegado a " +
                    currentDestination.DisplayName
                );
            }

            OnDestinationReached?.Invoke(currentDestination);
        }
    }

    // Ejecuta el teletransporte y continúa la ruta.
    private void ExecuteNextTransition()
    {
        if (activeStepIndex >= activeRoute.Count)
        {
            FailCurrentTrip();
            return;
        }

        FloorRouteStep step = activeRoute[activeStepIndex];

        // Teletransportamos al NPC al otro extremo de las escaleras.
        if (!navigation.WarpTo(step.ExitPoint.position))
        {
            Debug.LogError(
                name + ": Ha fallado el teletransporte."
            );

            FailCurrentTrip();
            return;
        }

        FloorId previousFloor = step.FromFloor;
        FloorId newFloor = CurrentFloor.IsValid ? CurrentFloor : step.ToFloor;

        if (debugLogs)
        {
            Debug.Log(
                name + ": Ha cambiado de " +
                previousFloor + " a " + newFloor
            );
        }

        OnFloorChanged?.Invoke(previousFloor, newFloor);

        activeStepIndex++;

        // ¿Quedan más escaleras por recorrer?
        if (activeStepIndex < activeRoute.Count)
        {
            FloorRouteStep nextStep = activeRoute[activeStepIndex];

            if (!navigation.MoveTo(
                nextStep.EntryPoint.position,
                nextStep.ArrivalRadius))
            {
                Debug.LogError(
                    name + ": No puede llegar a la siguiente escalera."
                );

                CancelCurrentTrip();
            }

            return;
        }

        // Ya estamos en la planta de destino.
        followingFloorRoute = false;
        activeRoute.Clear();
        activeStepIndex = 0;

        // Continuamos hacia el destino definitivo.
        if (currentDestinationSlot == null ||
            !navigation.MoveTo(currentDestinationSlot.position))
        {
            Debug.LogError(
                name + ": No puede llegar al destino definitivo."
            );

            CancelCurrentTrip();
        }
    }

    private void ClearRoute()
    {
        followingFloorRoute = false;
        activeRoute.Clear();
        activeStepIndex = 0;
    }

    // Cancela el viaje completo y libera el destino.


    public void CancelCurrentTrip()
    {
        bool wasMoving = IsMoving;

        NPCDestination cancelledDestination = currentDestination;

        // Detenemos el agente.
        if (navigation != null)
        {
            navigation.StopMoving();
        }

        // Cancelamos las transiciones pendientes.
        ClearRoute();

        // Liberamos la reserva.
        ReleaseCurrentDestination();

        if (wasMoving && cancelledDestination != null)
        {
            OnMovementCancelled?.Invoke(cancelledDestination);
        }
    }



    // Libera la reserva al terminar la actividad.
    public void ReleaseCurrentDestination()
    {
        if (currentDestination != null)
        {
            currentDestination.Release(gameObject);
        }

        currentDestination = null;
        currentDestinationSlot = null;
    }

    private void FailCurrentTrip()
    {
        NPCDestination failedDestination = currentDestination;

        navigation.StopMoving();

        ClearRoute();

        ReleaseCurrentDestination();

        if (failedDestination != null)
        {
            Debug.LogWarning(
                name + ": El desplazamiento ha fallado."
            );

            OnMovementFailed?.Invoke(failedDestination);
        }
    }
}
