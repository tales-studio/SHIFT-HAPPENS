using System.Collections.Generic;
using UnityEngine;

public interface IFlashlightTarget
{
    void OnLit();
}

// Gira la linterna hacia el ratón (o el stick derecho) y avisa a lo que toca su haz.
// Funciona con cámara ortográfica y en perspectiva.
[RequireComponent(typeof(Collider2D))]
public class FlashlightLogic : MonoBehaviour
{
    [Tooltip("Opcional: si está vacío usa Camera.main (la del CinemachineBrain).")]
    [SerializeField] private Camera cam;

    [SerializeField, Range(0f, 1f)] private float stickDeadzone = 0.3f;

    [Tooltip("Desactívalo para simular la linterna apagada.")]
    [SerializeField] private bool isOn = true;

    private readonly Dictionary<Collider2D, IFlashlightTarget> targetCache = new Dictionary<Collider2D, IFlashlightTarget>();
    private readonly Dictionary<IFlashlightTarget, int> targetRefCounts = new Dictionary<IFlashlightTarget, int>();
    private readonly List<IFlashlightTarget> activeTargets = new List<IFlashlightTarget>();

    private IPlayerInput input;
    private FlashlightHand hand;
    private Camera cachedMainCamera;

    private Vector2 AimOrigin => hand != null ? hand.AimOrigin : (Vector2)transform.position;

    public bool IsOn
    {
        get => isOn;
        set => isOn = value;
    }

    private void Awake()
    {
        input = GetComponentInParent<IPlayerInput>();
        hand = GetComponent<FlashlightHand>();
        if (input == null) Debug.LogWarning(name + ": la linterna no encuentra el input del jugador.", this);
    }

    private void OnDisable()
    {
        targetRefCounts.Clear();
        activeTargets.Clear();
    }

    private void Update()
    {
        if (input == null || !input.IsAimActive) return;

        Vector2 direction;
        if (input.UsingGamepad)
        {
            direction = input.AimStick;
            if (direction.sqrMagnitude < stickDeadzone * stickDeadzone) return;
        }
        else if (!TryGetPointerDirection(out direction))
        {
            return;
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
    }

    private void FixedUpdate()
    {
        if (!isOn || activeTargets.Count == 0) return;

        for (int i = activeTargets.Count - 1; i >= 0; i--)
        {
            IFlashlightTarget target = activeTargets[i];
            if (target as Object == null)
            {
                targetRefCounts.Remove(target);
                activeTargets.RemoveAt(i);
                continue;
            }
            target.OnLit();
        }
    }

    private bool TryGetPointerDirection(out Vector2 direction)
    {
        direction = Vector2.zero;

        Camera camera = ResolveCamera();
        if (camera == null) return false;

        // Rayo desde la cámara a través del ratón
        Ray ray = camera.ScreenPointToRay(input.AimScreenPosition);

        // Plano del juego
        Plane gamePlane = new Plane(Vector3.forward, transform.position);
        if (!gamePlane.Raycast(ray, out float distance)) return false;

        Vector2 mouseWorld = ray.GetPoint(distance);
        direction = mouseWorld - AimOrigin;
        return direction.sqrMagnitude >= 0.0001f;
    }

    private Camera ResolveCamera()
    {
        if (cam != null) return cam;
        if (cachedMainCamera == null) cachedMainCamera = Camera.main;
        return cachedMainCamera;
    }

    private IFlashlightTarget TargetOf(Collider2D other)
    {
        if (targetCache.TryGetValue(other, out IFlashlightTarget cached)) return cached;

        IFlashlightTarget found = other.GetComponentInParent<IFlashlightTarget>();
        targetCache[other] = found;
        return found;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        IFlashlightTarget target = TargetOf(other);
        if (target == null) return;

        if (!targetRefCounts.TryGetValue(target, out int count))
        {
            targetRefCounts[target] = 1;
            activeTargets.Add(target);
        }
        else
        {
            targetRefCounts[target] = count + 1;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        IFlashlightTarget target = TargetOf(other);
        if (target == null) return;
        if (!targetRefCounts.TryGetValue(target, out int count)) return;

        if (count <= 1)
        {
            targetRefCounts.Remove(target);
            activeTargets.Remove(target);
        }
        else
        {
            targetRefCounts[target] = count - 1;
        }
    }
}
