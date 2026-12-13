using System;
using ShiftHappens.Sequences;
using UnityEngine;

public class ShiftClock : MonoBehaviour, IClockSource, ISnapshotSource
{
    [SerializeField] private int startHour = 22;
    [SerializeField] private int endHour = 6;
    [SerializeField] private float fastForwardMinutesPerSecond = 30f;
    //[SerializeField] private float realSecondsPerGameHour = 225f;
    //[SerializeField] private float debugSpeedMultiplier = 1f;
    //private int elapsedGameHours;
    //private float elapsedTime;
    //private int hoursAlreadyNotified;

    private float elapsedMinutes;
    private int hoursNotified;
    private bool isRunning;
    private float targetMinutes;
    public int StartHour => startHour;
    public int TotalHours => (endHour - startHour + 24) % 24;
    public float TotalMinutes => TotalHours * 60f;
    public int CurrentHour => (startHour + (int)(elapsedMinutes / 60f)) % 24;
    public int CurrentMinute => (int)(elapsedMinutes % 60f);
    public string TimeString => ClockSettings.Format(CurrentHour, CurrentMinute);
    public string EndTimeString => ClockSettings.Format(endHour, 0);
    public bool IsFastForwarding => isRunning && elapsedMinutes < targetMinutes;
    public event Action<int> OnHourChanged;
    public event Action<float> OnTimeAdvanced;
    public event Action OnShiftEnded;

    public void AdvanceTime(float gameMinutes)
    {
        if (!isRunning || gameMinutes <= 0f) return;

        targetMinutes = Mathf.Min(targetMinutes + gameMinutes, TotalMinutes);
    }

    private void Update()
    {
        if (!isRunning || elapsedMinutes >= targetMinutes) return;

        FastForward();
        NotifyPassedHours();
        CheckShiftEnd();
    }

    //private void Update()
    //{
    //    if (!isRunning) return;
    //
    //    elapsedTime += Time.deltaTime * debugSpeedMultiplier;
    //    UpdateHours();
    //}
    //
    //private void UpdateHours()
    //{
    //    elapsedGameHours = (int)(elapsedTime / realSecondsPerGameHour);
    //    while (hoursAlreadyNotified < elapsedGameHours)
    //    {
    //        hoursAlreadyNotified++;
    //        OnHourChanged?.Invoke((startHour + hoursAlreadyNotified) % 24);
    //    }
    //}

    public void StartClock()
    {
        isRunning = true;
        OnHourChanged?.Invoke(startHour); 
    }
    public void ResetClock()
    {
        elapsedMinutes = 0f;
        hoursNotified = 0;
        targetMinutes = 0f;
        //elapsedTime = 0;
        NotifyTimeSet();
    }

    public ISnapshot Capture() => new Snapshot(this);

    private void NotifyTimeSet() => OnTimeAdvanced?.Invoke(0f);

    public void StopClock() => isRunning = false;
    public void ResumeClock() => isRunning = true;

    [ContextMenu("Debug: Advance 1 hour")]
    private void DebugAdvanceHour() => AdvanceTime(60f);

    private void FastForward()
    {
        float previous = elapsedMinutes;
        elapsedMinutes = Mathf.MoveTowards(elapsedMinutes, targetMinutes, fastForwardMinutesPerSecond * Time.deltaTime);
        OnTimeAdvanced?.Invoke(elapsedMinutes - previous);
    }

    private void NotifyPassedHours()
    {
        int hoursPassed = (int)(elapsedMinutes / 60f);
        while (hoursNotified < hoursPassed)
        {
            hoursNotified++;
            OnHourChanged?.Invoke((startHour + hoursNotified) % 24);
        }
    }

    private void CheckShiftEnd()
    {
        if (elapsedMinutes < TotalMinutes) return;

        isRunning = false;
        OnShiftEnded?.Invoke();
    }

    private sealed class Snapshot : ISnapshot
    {
        private readonly ShiftClock clock;
        private readonly float elapsedMinutes;
        private readonly float targetMinutes;
        private readonly int hoursNotified;
        private readonly bool isRunning;

        public Snapshot(ShiftClock clock)
        {
            this.clock = clock;
            elapsedMinutes = clock.elapsedMinutes;
            targetMinutes = clock.targetMinutes;
            hoursNotified = clock.hoursNotified;
            isRunning = clock.isRunning;
        }

        public void Restore()
        {
            if (clock == null) return;

            clock.elapsedMinutes = elapsedMinutes;
            clock.targetMinutes = targetMinutes;
            clock.hoursNotified = hoursNotified;
            clock.isRunning = isRunning;
            clock.NotifyTimeSet();
        }
    }
}
