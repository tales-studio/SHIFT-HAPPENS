using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public class PhoneClock : MonoBehaviour
{
    private TMP_Text label;
    private IClockSource clock;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void Start()
    {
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
        Refresh();
    }

    private void Refresh()
    {
        label.text = clock.TimeString;
    }
}
