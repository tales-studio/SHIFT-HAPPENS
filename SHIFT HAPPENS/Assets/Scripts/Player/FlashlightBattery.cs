using ShiftHappens.Sequences;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(FlashlightLogic))]
public class FlashlightBattery : MonoBehaviour, ILockable, IBatteryState, ISnapshotSource
{
    [SerializeField, Min(1f)] private float secondsPerBattery = 50f;
    [SerializeField, Min(0f)] private float swapSeconds = 2.5f;
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.2f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;
    [SerializeField] private LightFlicker flicker;
    [SerializeField] private SoundId showSound = SoundId.FlashlightOn;
    [SerializeField] private SoundId hideSound = SoundId.FlashlightOff;
    [SerializeField] private SoundId swapSound = SoundId.FlashlightReload;
    [SerializeField] private SoundId lowBatterySound = SoundId.FlashlightLowBattery;

    private FlashlightLogic flashlight;
    private readonly LockSet locks = new LockSet();

    private PlayerInputReader input;
    private Light2D[] beams;
    private float[] beamIntensities;
    private float lightFade;
    private float charge;
    private float swapTimer;
    private bool isShown;
    private bool warnedLow;

    public float ChargeNormalization => charge / secondsPerBattery;
    public bool IsEmpty => charge <= 0f;
    public bool IsLow => ChargeNormalization <= lowThreshold;
    public bool IsSwapping => swapTimer > 0f;
    public float SwapNormalization => swapSeconds > 0f ? 1f - swapTimer / swapSeconds : 1f;
    public bool IsShown => isShown && !IsLocked;
    public bool IsLit => IsShown && !IsEmpty && !IsSwapping;
    public LockTarget LockTarget => LockTarget.Flashlight;
    public bool IsLocked => locks.IsLocked;

    public void AddLock(object source)
    {
        locks.Add(source);
        ApplyLight();
    }

    public void RemoveLock(object source)
    {
        locks.Remove(source);
        ApplyLight();
    }

    public ISnapshot Capture() => new Snapshot(this);

    private void Awake()
    {
        flashlight = GetComponent<FlashlightLogic>();
        beams = GetComponentsInChildren<Light2D>(true);
        beamIntensities = SaveIntensities(beams);
        input = GetComponentInParent<PlayerInputReader>();
        if (flicker == null) flicker = GetComponent<LightFlicker>();
        charge = secondsPerBattery;
        ApplyLight();
    }

    private void OnEnable()
    {
        if (input != null) input.Reloaded += HandleButton;
        Lockables.Register(this);
    }

    private void OnDisable()
    {
        if (input != null) input.Reloaded -= HandleButton;
        Lockables.Unregister(this);
    }

    private void Update()
    {
        FadeLights(Time.deltaTime);
        if (IsLocked) return;

        if (IsSwapping)
        {
            TickSwap(Time.deltaTime);
            return;
        }

        if (IsLit) Drain(Time.deltaTime);
    }

    private void HandleButton()
    {
        if (IsLocked || IsSwapping) return;

        if (IsEmpty) StartSwap();
        else Toggle();
    }

    private void Toggle()
    {
        isShown = !isShown;
        AudioServices.Sfx.Play(isShown ? showSound : hideSound);
        ApplyLight();
    }

    private void StartSwap()
    {
        isShown = true;
        swapTimer = swapSeconds;
        ApplyLight();
        AudioServices.Sfx.Play(swapSound);

        if (!IsSwapping) FinishSwap();
    }

    private void TickSwap(float seconds)
    {
        swapTimer -= seconds;
        if (IsSwapping) return;

        swapTimer = 0f;
        FinishSwap();
    }

    private void FinishSwap()
    {
        charge = secondsPerBattery;
        warnedLow = false;
        ApplyLight();
    }

    private void Drain(float seconds)
    {
        charge = Mathf.Max(0f, charge - seconds);
        if (IsLow) WarnLow();
        if (IsEmpty) ApplyLight();
    }

    private void WarnLow()
    {
        if (warnedLow) return;

        warnedLow = true;
        AudioServices.Sfx.Play(lowBatterySound);
        ApplyLight();
    }

    private void FadeLights(float seconds)
    {
        float target = IsLit ? 1f : 0f;
        if (Mathf.Approximately(lightFade, target)) return;

        lightFade = Mathf.MoveTowards(lightFade, target, seconds / fadeDuration);
        ApplyLight();
    }

    private void ApplyLight()
    {
        flashlight.IsOn = IsLit;
        bool flickering = IsLit && IsLow && lightFade >= 1f;

        if (flicker != null && !flickering) flicker.enabled = false;
        ApplyBeams();
        if (flicker != null && flickering) flicker.enabled = true;
    }

    private void ApplyBeams()
    {
        bool flickerOwnsIntensity = flicker != null && flicker.enabled;

        for (int i = 0; i < beams.Length; i++)
        {
            beams[i].enabled = lightFade > 0f;
            if (!flickerOwnsIntensity) beams[i].intensity = beamIntensities[i] * lightFade;
        }
    }

    private static float[] SaveIntensities(Light2D[] lights)
    {
        float[] intensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            intensities[i] = lights[i].intensity;
        }

        return intensities;
    }

    private sealed class Snapshot : ISnapshot
    {
        private readonly FlashlightBattery battery;
        private readonly float charge;
        private readonly float swapTimer;
        private readonly bool isShown;
        private readonly bool warnedLow;

        public Snapshot(FlashlightBattery battery)
        {
            this.battery = battery;
            charge = battery.charge;
            swapTimer = battery.swapTimer;
            isShown = battery.isShown;
            warnedLow = battery.warnedLow;
        }

        public void Restore()
        {
            if (battery == null) return;

            battery.charge = charge;
            battery.swapTimer = swapTimer;
            battery.isShown = isShown;
            battery.warnedLow = warnedLow;
            battery.ApplyLight();
        }
    }
}
