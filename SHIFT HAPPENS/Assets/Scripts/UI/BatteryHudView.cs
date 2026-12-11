using UnityEngine;
using UnityEngine.UI;
using ShiftHappens.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public class BatteryHudView : MonoBehaviour
{
    [SerializeField] private Image[] bars = new Image[0];
    [SerializeField] private GameObject swapPrompt;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color lowColor = new Color(0.9f, 0.15f, 0.15f, 1f);
    [SerializeField, Min(0.1f)] private float blinkSpeed = 4f;
    [SerializeField, Range(0f, 1f)] private float blinkMinAlpha = 0.25f;
    [SerializeField, Min(0.1f)] private float drainPulseSpeed = 0.8f;
    [SerializeField, Range(0f, 1f)] private float drainPulseMinAlpha = 0.05f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;

    [Header("Buzz")]
    [SerializeField] private RectTransform visuals;
    [SerializeField, Min(0f)] private float buzzAngle = 12f;
    [SerializeField, Min(0f)] private float buzzDuration = 0.5f;
    [SerializeField, Min(1)] private int buzzShakes = 4;
    [SerializeField, Min(0.1f)] private float buzzInterval = 1.5f;

    private readonly BatteryHudPresenter presenter = new BatteryHudPresenter();
    private CanvasGroup group;
    private IBatteryState battery;
    private float buzzClock;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    private void OnEnable()
    {
        UIServices.Changed += BindBattery;
        BindBattery();
    }

    private void OnDisable()
    {
        UIServices.Changed -= BindBattery;
    }

    private void Start()
    {
        BindBattery();
        if (battery == null) Debug.LogWarning(name + ": no battery registered in UIServices.", this);
    }

    private void BindBattery()
    {
        IBatteryState next = UIServices.Battery;
        if (ReferenceEquals(battery, next)) return;

        battery = next;
        presenter.Reset();
    }

    private void Update()
    {
        BatteryHudState state = presenter.Evaluate(battery, bars.Length);
        Fade(state.ShouldShow ? 1f : 0f);
        if (battery == null || group.alpha <= 0f) return;

        Render(in state);
    }

    private void Fade(float target)
    {
        if (Mathf.Approximately(group.alpha, target)) return;

        group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / fadeDuration);
    }

    private void Render(in BatteryHudState state)
    {
        if (presenter.ConsumeDiscreteChange(in state)) ShowDiscreteState(in state);

        if (!state.IsLow)
        {
            TintTopBar(state.LitBars, state.IsLevelChanging ? DrainPulse() : normalColor);
            return;
        }

        TintBars(LowBlink());
        Buzz();
    }

    private void ShowDiscreteState(in BatteryHudState state)
    {
        for (int i = 0; i < bars.Length; i++)
        {
            if (bars[i] != null) bars[i].enabled = i < state.LitBars;
        }

        if (!state.IsLow)
        {
            TintBars(normalColor);
            StopBuzz();
        }

        if (swapPrompt != null) swapPrompt.SetActive(state.IsEmpty);
    }

    private void Buzz()
    {
        if (visuals == null || buzzDuration <= 0f) return;

        buzzClock += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01((buzzClock % buzzInterval) / buzzDuration);
        visuals.localRotation = Quaternion.Euler(0f, 0f, UITween.ShakeAngle(progress, buzzShakes, buzzAngle));
    }

    private void StopBuzz()
    {
        buzzClock = 0f;
        if (visuals != null) visuals.localRotation = Quaternion.identity;
    }

    private void TintBars(Color color)
    {
        for (int i = 0; i < bars.Length; i++)
        {
            if (bars[i] != null) bars[i].color = color;
        }
    }

    private void TintTopBar(int litBars, Color color)
    {
        if (litBars <= 0 || litBars > bars.Length || bars[litBars - 1] == null) return;

        bars[litBars - 1].color = color;
    }

    private Color LowBlink() => Faded(lowColor, Time.unscaledTime * blinkSpeed, blinkMinAlpha);

    private Color DrainPulse() => Faded(normalColor, Time.time * drainPulseSpeed, drainPulseMinAlpha);

    private static Color Faded(Color color, float time, float minAlpha)
    {
        color.a *= Mathf.Lerp(minAlpha, 1f, Mathf.PingPong(time, 1f));
        return color;
    }
}
