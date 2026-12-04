using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light2D))]
public class LightFlicker : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float speed = 1f;
    [SerializeField, Range(0f, 1f)] private float intensityFlicker = 0.35f;
    [SerializeField, Range(0f, 1f)] private float radiusFlicker = 0.12f;
    [SerializeField, Min(0f)] private float sway = 0.15f;

    private Light2D target;
    private float baseIntensity;
    private float baseRadius;
    private Vector3 basePosition;
    private float lastIntensity;
    private float lastFactor = 1f;
    private float seed;

    private void Awake()
    {
        target = GetComponent<Light2D>();
        seed = Random.value * 100f;
    }

    private void OnEnable()
    {
        baseIntensity = target.intensity;
        baseRadius = target.pointLightOuterRadius;
        basePosition = transform.localPosition;
        lastIntensity = baseIntensity;
        lastFactor = 1f;
    }

    private void OnDisable()
    {
        FollowOutsideChanges();
        target.intensity = baseIntensity;
        target.pointLightOuterRadius = baseRadius;
        transform.localPosition = basePosition;
    }

    private void Update()
    {
        FollowOutsideChanges();

        float time = Time.time * speed + seed;
        float flame = Noise(time) * 0.7f + Noise(time * 2.7f + 31f) * 0.3f;

        lastFactor = 1f + flame * intensityFlicker;
        lastIntensity = baseIntensity * lastFactor;
        target.intensity = lastIntensity;
        target.pointLightOuterRadius = baseRadius * (1f + flame * radiusFlicker);

        Vector3 offset = new Vector3(Noise(time * 0.5f + 57f), Noise(time * 0.5f + 83f) * 0.5f, 0f) * sway;
        transform.localPosition = basePosition + offset;
    }

    private void FollowOutsideChanges()
    {
        if (Mathf.Approximately(target.intensity, lastIntensity) || lastFactor <= 0f) return;

        baseIntensity = target.intensity / lastFactor;
        lastIntensity = target.intensity;
    }

    private float Noise(float time) => Mathf.PerlinNoise(time, seed) * 2f - 1f;
}
