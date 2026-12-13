using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Zona que queda detrás de una pared. Mientras el jugador está dentro, sus luces
// salen desde justo encima del muro (borde superior de este trigger), así la
// sala se sigue iluminando y el ShadowCaster2D de arriba deja la pared a oscuras.
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
[DefaultExecutionOrder(100)] // después de FlashlightHand, que coloca la linterna
public class WallBehindZone : MonoBehaviour
{
    private class LiftedLight
    {
        public Transform transform;
        public Vector3 rest;    // posición local sin levantar
        public Vector3 applied; // la última que puso esta zona
    }

    private readonly List<LiftedLight> lights = new List<LiftedLight>();
    private BoxCollider2D zone;

    private void Awake() => zone = GetComponent<BoxCollider2D>();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayerBody(other)) return;

        Release();
        foreach (Light2D light in other.GetComponentsInChildren<Light2D>(true))
        {
            Transform target = light.transform;
            lights.Add(new LiftedLight { transform = target, rest = target.localPosition, applied = target.localPosition });
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayerBody(other)) Release();
    }

    private void OnDisable() => Release();

    private void LateUpdate()
    {
        if (lights.Count == 0) return;

        float minY = zone.bounds.max.y;
        foreach (LiftedLight light in lights)
        {
            if (light.transform == null) continue;

            // Si otro script la ha movido, esa pasa a ser su posición de reposo
            if (light.transform.localPosition != light.applied) light.rest = light.transform.localPosition;
            light.transform.localPosition = light.rest;

            Vector3 position = light.transform.position;
            if (position.y < minY)
            {
                position.y = minY;
                light.transform.position = position;
            }
            light.applied = light.transform.localPosition;
        }
    }

    private void Release()
    {
        foreach (LiftedLight light in lights)
        {
            if (light.transform != null && light.transform.localPosition == light.applied)
                light.transform.localPosition = light.rest;
        }
        lights.Clear();
    }

    private static bool IsPlayerBody(Collider2D other) => !other.isTrigger && other.CompareTag("Player");
}
