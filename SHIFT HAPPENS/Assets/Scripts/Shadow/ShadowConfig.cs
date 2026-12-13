using System;
using UnityEngine;

// Parámetros de un nivel de la Sombra
[Serializable]
public class ShadowLevelSettings
{
    [Tooltip("Velocidad al deambular, buscar, investigar o rondar.")]
    [Min(0f)] public float moveSpeed = 2f;

    [Tooltip("Velocidad al perseguir. El nivel 1 no persigue y no la usa.")]
    [Min(0f)] public float chaseSpeed = 4f;

    [Tooltip("Distancia a la que ve a Ramón.")]
    [Min(0f)] public float detectionRadius = 4f;

    [Tooltip("Distancia a la que lo pierde. Debe ser mayor que la de detección.")]
    [Min(0f)] public float loseRadius = 6f;

    [Tooltip("Nivel 1: radio alrededor de la Sombra. Nivel 2: alrededor de Ramón (amplio). Nivel 3: error alrededor de Ramón (pequeño).")]
    [Min(0f)] public float searchRadius = 6f;

    [Tooltip("Cada cuánto cambia de punto de búsqueda aunque no haya llegado.")]
    [Min(0.1f)] public float searchInterval = 6f;

    [Tooltip("Distancia a Ramón a la que reaparece al entrar en este nivel desde Inactiva o Ausente.")]
    [Min(0f)] public float spawnDistance = 12f;
}

// Configuración de la Sombra (especificación 3.5: umbrales, margen, radios, velocidades, intervalo)
[CreateAssetMenu(fileName = "ShadowConfig", menuName = "Shift Happens/Shadow Config")]
public class ShadowConfig : ScriptableObject
{
    [Header("Niveles según el BPM")]
    [Tooltip("BPM a partir del cual sube al nivel 2.")]
    public float thresholdL2 = 100f;

    [Tooltip("BPM a partir del cual sube al nivel 3.")]
    public float thresholdL3 = 140f;

    [Tooltip("Margen (histéresis): para bajar de nivel el BPM tiene que quedar este valor por debajo del umbral.")]
    [Min(0f)] public float margin = 10f;

    [Header("Parámetros de cada nivel")]
    public ShadowLevelSettings level1 = new ShadowLevelSettings
    {
        moveSpeed = 1.5f, chaseSpeed = 0f, detectionRadius = 4f, loseRadius = 6f,
        searchRadius = 6f, searchInterval = 6f, spawnDistance = 14f
    };

    public ShadowLevelSettings level2 = new ShadowLevelSettings
    {
        moveSpeed = 2.5f, chaseSpeed = 4f, detectionRadius = 5f, loseRadius = 8f,
        searchRadius = 12f, searchInterval = 8f, spawnDistance = 12f
    };

    public ShadowLevelSettings level3 = new ShadowLevelSettings
    {
        moveSpeed = 3.5f, chaseSpeed = 5.2f, detectionRadius = 7f, loseRadius = 11f,
        searchRadius = 3f, searchInterval = 1.5f, spawnDistance = 9f
    };

    public ShadowLevelSettings GetLevel(int level)
    {
        if (level <= 1) return level1;
        if (level == 2) return level2;
        return level3;
    }

    [Header("Nivel 1: observar")]
    [Tooltip("Distancia a la que se queda mirando a Ramón.")]
    [Min(0f)] public float observeDistance = 3f;

    [Header("Nivel 2: investigar")]
    [Tooltip("Segundos que espera en la última posición conocida antes de volver a buscar.")]
    [Min(0f)] public float investigateWait = 2f;

    [Header("Nivel 3: rondar la taquilla")]
    [Tooltip("Radio del anillo que recorre alrededor de la taquilla. Cuanto mayor, más fácil escapar.")]
    [Min(0f)] public float prowlRadius = 6f;

    [Tooltip("Segundos que ronda antes de volver a rastrear.")]
    [Min(0f)] public float prowlDuration = 10f;

    [Tooltip("Cada cuánto elige otro punto del anillo.")]
    [Min(0.1f)] public float prowlPointInterval = 2.5f;

    [Header("Captura")]
    [Tooltip("Distancia a la que atrapa a Ramón (solo niveles 2 y 3).")]
    [Min(0f)] public float catchRadius = 0.6f;

    [Tooltip("Duración del susto antes de reiniciar el Outbreak.")]
    [Min(0f)] public float scareDuration = 1.5f;

    [Header("Aparición")]
    [Tooltip("Segundos tras empezar (o reiniciar) el Outbreak hasta que aparece.")]
    [Min(0f)] public float activationDelay = 5f;

    [Tooltip("Segundos mínimos ausente (zona segura o cambio de planta) antes de reaparecer.")]
    [Min(0f)] public float reappearDelay = 3f;

    [Header("Navegación y detección")]
    [Tooltip("Cada cuánto recalcula el camino al perseguir u observar.")]
    [Min(0.05f)] public float repathInterval = 0.2f;

    [Tooltip("Si está marcado, solo detecta a Ramón si no hay paredes en medio.")]
    public bool requireLineOfSight = true;
}
