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
    [SerializeField] private Light2D[] followers = new Light2D[0];

    private static Camera cachedCamera;
    private static int cachedCameraFrame = -1;
    private static Vector3 cachedCameraPos;
    private static float cachedHalfW;
    private static float cachedHalfH;

    private Light2D target;
    private float baseIntensity;
    private float baseRadius;
    private float lastRadius;
    private float[] followerIntensities = new float[0];
    private Vector3 basePosition;
    private float lastIntensity;
    private float lastFactor = 1f;
    private float seed;

    private bool Sways => sway > 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        cachedCamera = null;
        cachedCameraFrame = -1;
    }

    private void Awake()
    {
        target = GetComponent<Light2D>();
        seed = Random.value * 100f;
    }

    private void OnEnable()
    {
        baseIntensity = target.intensity;
        baseRadius = target.pointLightOuterRadius;
        lastRadius = baseRadius;
        basePosition = transform.localPosition;
        lastIntensity = baseIntensity;
        lastFactor = 1f;
        SaveFollowers();
    }

    private void OnDisable()
    {
        FollowOutsideChanges();
        target.intensity = baseIntensity;
        target.pointLightOuterRadius = baseRadius;
        if (Sways) transform.localPosition = basePosition;
        ScaleFollowers(1f);
    }

    private void Update()
    {
        FollowOutsideChanges();
        if (!target.enabled || !IsNearCamera()) return;

        float time = Time.time * speed + seed;
        float flame = Noise(time) * 0.7f + Noise(time * 2.7f + 31f) * 0.3f;

        lastFactor = 1f + flame * intensityFlicker;
        lastIntensity = baseIntensity * lastFactor;
        target.intensity = lastIntensity;

        if (radiusFlicker > 0f)
        {
            float wantedRadius = baseRadius * (1f + flame * radiusFlicker);
            if (Mathf.Abs(wantedRadius - lastRadius) > 0.02f)
            {
                lastRadius = wantedRadius;
                target.pointLightOuterRadius = wantedRadius;
            }
        }

        ScaleFollowers(lastFactor);

        if (!Sways) return;

        Vector3 offset = new Vector3(Noise(time * 0.5f + 57f), Noise(time * 0.5f + 83f) * 0.5f, 0f) * sway;
        transform.localPosition = basePosition + offset;
    }

    private bool IsNearCamera()
    {
        int frame = Time.frameCount;
        if (cachedCameraFrame != frame)
        {
            cachedCameraFrame = frame;
            if (cachedCamera == null || !cachedCamera.isActiveAndEnabled) cachedCamera = Camera.main;

            if (cachedCamera != null)
            {
                cachedCameraPos = cachedCamera.transform.position;
                if (cachedCamera.orthographic)
                {
                    cachedHalfH = cachedCamera.orthographicSize;
                }
                else
                {
                    float depth = Mathf.Max(1f, Mathf.Abs(cachedCameraPos.z));
                    cachedHalfH = depth * Mathf.Tan(cachedCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                }
                cachedHalfW = cachedHalfH * cachedCamera.aspect;
            }
        }

        if (cachedCamera == null) return true;

        Vector3 pos = transform.position;
        float margin = baseRadius + 6f;
        return Mathf.Abs(pos.x - cachedCameraPos.x) <= cachedHalfW + margin &&
               Mathf.Abs(pos.y - cachedCameraPos.y) <= cachedHalfH + margin;
    }

    private void SaveFollowers()
    {
        followerIntensities = new float[followers.Length];
        for (int i = 0; i < followers.Length; i++)
        {
            if (followers[i] != null) followerIntensities[i] = followers[i].intensity;
        }
    }

    private void ScaleFollowers(float factor)
    {
        for (int i = 0; i < followers.Length && i < followerIntensities.Length; i++)
        {
            if (followers[i] != null) followers[i].intensity = followerIntensities[i] * factor;
        }
    }

    private void FollowOutsideChanges()
    {
        if (Mathf.Approximately(target.intensity, lastIntensity) || lastFactor <= 0f) return;

        baseIntensity = target.intensity / lastFactor;
        lastIntensity = target.intensity;
    }

    private float Noise(float time) => Mathf.PerlinNoise(time, seed) * 2f - 1f;
}
