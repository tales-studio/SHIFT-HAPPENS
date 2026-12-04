using UnityEngine;
using UnityEngine.UI;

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

    private CanvasGroup group;
    private FlashlightBattery battery;
    private int shownBars = -1;
    private bool shownLow;
    private bool shownEmpty;
    private float buzzClock;

    private bool IsLow => battery.IsLow && !battery.IsSwapping;
    private bool IsEmpty => battery.IsEmpty && !battery.IsSwapping;
    private float Level => battery.IsSwapping ? battery.SwapNormalization : battery.ChargeNormalization;
    private float TargetAlpha => battery != null && battery.IsShown ? 1f : 0f;
    private bool IsLevelChanging => battery.IsLit || battery.IsSwapping;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    private void Start()
    {
        if (Player.Instance != null && Player.Instance.Flashlight != null)
            battery = Player.Instance.Flashlight.GetComponent<FlashlightBattery>();

        if (battery == null) Debug.LogWarning(name + ": no FlashlightBattery found on the player.", this);
    }

    private void Update()
    {
        Fade();
        if (battery == null || group.alpha <= 0f) return;

        Refresh();
    }

    private void Fade()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, TargetAlpha, Time.unscaledDeltaTime / fadeDuration);
    }

    private void Refresh()
    {
        int litBars = Mathf.CeilToInt(Level * bars.Length);
        bool low = IsLow;
        bool empty = IsEmpty;

        if (litBars != shownBars || low != shownLow || empty != shownEmpty) ShowState(litBars, low, empty);
        if (!low)
        {
            TintTopBar(litBars, IsLevelChanging ? DrainPulse() : normalColor);
            return;
        }

        TintBars(LowBlink());
        Buzz();
    }

    private void ShowState(int litBars, bool low, bool empty)
    {
        shownBars = litBars;
        shownLow = low;
        shownEmpty = empty;

        for (int i = 0; i < bars.Length; i++)
        {
            if (bars[i] != null) bars[i].enabled = i < litBars;
        }

        if (!low)
        {
            TintBars(normalColor);
            StopBuzz();
        }

        if (swapPrompt != null) swapPrompt.SetActive(empty);
    }

    private void Buzz()
    {
        if (visuals == null) return;

        buzzClock += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(buzzClock % buzzInterval / buzzDuration);
        float angle = Mathf.Sin(progress * buzzShakes * Mathf.PI * 2f) * buzzAngle * (1f - progress);
        visuals.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void StopBuzz()
    {
        buzzClock = 0f;
        if (visuals != null) visuals.localRotation = Quaternion.identity;
    }

    private void TintBars(Color color)
    {
        foreach (Image bar in bars)
        {
            if (bar != null) bar.color = color;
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
