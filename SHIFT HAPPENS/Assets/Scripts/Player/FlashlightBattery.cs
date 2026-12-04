using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(FlashlightLogic))]
public class FlashlightBattery : MonoBehaviour
{
    [SerializeField, Min(1f)] private float secondsPerBattery = 50f;

    private FlashlightLogic flashlight;
    private Light2D beam;
    private float charge;

    public float ChargeNormalization => charge / secondsPerBattery;
    public bool IsEmpty => charge <= 0f;
    public bool IsLit => !IsEmpty;

    private void Awake()
    {
        flashlight = GetComponent<FlashlightLogic>();
        beam = GetComponent<Light2D>();
        charge = secondsPerBattery;
        ApplyLight();
    }

    private void Update()
    {
        if (!IsLit) return;

        Drain(Time.deltaTime);
    }

    public void Refill()
    {
        charge = secondsPerBattery;
        ApplyLight();
    }

    private void Drain(float seconds)
    {
        charge = Mathf.Max(0f, charge - seconds);
        if (IsEmpty) ApplyLight();
    }

    private void ApplyLight()
    {
        flashlight.IsOn = IsLit;
        if (beam != null) beam.enabled = IsLit;
    }
}
