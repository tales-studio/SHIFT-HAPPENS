using ShiftHappens.Sequences;

public class StartShiftStep : SequenceStep
{
    protected override void OnEnter()
    {
        StartShift();
        Complete();
    }

    protected override void OnFastForward()
    {
        StartShift();
    }

    private static void StartShift()
    {
        if (GameManager.Instance != null) GameManager.Instance.StartShiftAfterTutorial();
    }
}
