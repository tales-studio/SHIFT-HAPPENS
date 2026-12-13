using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Zona segura: va en cada luz de emergencia (Light2D).
// Mientras la luz está encendida, el círculo de su radio exterior
// (multiplicado por radiusFactor) es zona segura:
// la Sombra no entra y el BPM sube más despacio.
[DisallowMultipleComponent]
[RequireComponent(typeof(Light2D))]
public class SafeZone : MonoBehaviour
{
    private static readonly List<SafeZone> zones = new List<SafeZone>();

    [Tooltip("Parte del radio exterior de la luz que cuenta como segura. El borde tenue no protege.")]
    [SerializeField, Range(0.1f, 1f)] private float radiusFactor = 0.8f;

    [Tooltip("Si es mayor que 0, se usa este radio en vez del de la luz (para luces que no son de tipo punto).")]
    [SerializeField, Min(0f)] private float radiusOverride = 0f;

    [Tooltip("Intensidad mínima para considerar la luz encendida.")]
    [SerializeField, Min(0f)] private float minIntensity = 0.05f;

    private Light2D lightSource;

    public float Radius
    {
        get
        {
            if (radiusOverride > 0f) return radiusOverride;
            if (lightSource == null) lightSource = GetComponent<Light2D>();
            return lightSource.pointLightOuterRadius * radiusFactor;
        }
    }

    // La zona solo protege si la luz está encendida
    public bool IsLit => lightSource != null && lightSource.enabled && lightSource.intensity >= minIntensity;

    private void Awake()
    {
        lightSource = GetComponent<Light2D>();
    }

    private void OnEnable()
    {
        if (!zones.Contains(this)) zones.Add(this);
    }

    private void OnDisable()
    {
        zones.Remove(this);
    }

    public bool Covers(Vector2 point)
    {
        if (!IsLit) return false;
        float radius = Radius;
        return ((Vector2)transform.position - point).sqrMagnitude <= radius * radius;
    }

    // Consulta global: ¿este punto está dentro de alguna zona segura?
    public static bool Contains(Vector2 point)
    {
        for (int i = 0; i < zones.Count; i++)
        {
            if (zones[i] != null && zones[i].Covers(point)) return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, Radius);
    }
}
