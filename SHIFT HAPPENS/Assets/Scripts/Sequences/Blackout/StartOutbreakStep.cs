using ShiftHappens.Sequences;

public class StartOutbreakStep : SequenceStep
{
    protected override void OnEnter()
    {
        StartOutbreak();
        Complete();
    }

    protected override void OnFastForward()
    {
        StartOutbreak();
    }

    private static void StartOutbreak()
    {
        if (GameManager.Instance != null) GameManager.Instance.StartOutbreak();
    }
}
