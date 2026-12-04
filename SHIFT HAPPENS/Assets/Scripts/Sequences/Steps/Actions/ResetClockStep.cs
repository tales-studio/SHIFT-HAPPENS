using ShiftHappens.Sequences;

public class ResetClockStep : SequenceStep
{
    protected override void OnEnter()
    {
        ShiftClock clock = GameManager.Instance != null ? GameManager.Instance.Clock : null;
        if (clock != null) clock.ResetClock();
        Complete();
    }
}
