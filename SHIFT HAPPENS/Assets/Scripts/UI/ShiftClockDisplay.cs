using TMPro;
using UnityEngine;

public class ShiftClockDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private float hourPulse = 0.15f;
    [SerializeField, Range(0f, 1f)] private float fastForwardDarken = 0.35f;
    [SerializeField] private float darkenFadeSpeed = 6f;

    private IClockSource clock;
    private float pulse;
    private float darken;
    private Color baseColor;
    private Vector3 baseScale = Vector3.one;

    private void Start()
    {
        baseScale = transform.localScale;
        if (timeText != null) baseColor = timeText.color;

        clock = UIServices.Clock;
        if (clock == null) return;

        clock.OnTimeAdvanced += HandleTimeAdvanced;
        clock.OnHourChanged += HandleHourChanged;
        ClockSettings.Changed += Refresh;

        Refresh();
    }

    private void OnDestroy()
    {
        if (clock == null) return;

        clock.OnTimeAdvanced -= HandleTimeAdvanced;
        clock.OnHourChanged -= HandleHourChanged;
        ClockSettings.Changed -= Refresh;
    }

    private void HandleTimeAdvanced(float minutes)
    {
        Refresh();
    }

    private void HandleHourChanged(int hour)
    {
        pulse = 1f;
    }

    private void Update()
    {
        UpdateDarken();

        if (pulse <= 0f) return;
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 3f);
        transform.localScale = baseScale * (1f + pulse * hourPulse);
    }

    private void UpdateDarken()
    {
        if (timeText == null || clock == null) return;

        float target = clock.IsFastForwarding ? 1f : 0f;
        if (Mathf.Approximately(darken, target)) return;

        darken = Mathf.MoveTowards(darken, target, Time.deltaTime * darkenFadeSpeed);
        Color dark = Color.Lerp(baseColor, Color.black, fastForwardDarken);
        dark.a = baseColor.a;
        timeText.color = Color.Lerp(baseColor, dark, darken);
    }

    private void Refresh()
    {
        if (timeText != null) timeText.text = clock.TimeString;
    }
}
