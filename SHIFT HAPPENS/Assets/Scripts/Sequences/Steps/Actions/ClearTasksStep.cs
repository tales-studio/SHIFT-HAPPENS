using ShiftHappens.Sequences;

public class ClearTasksStep : SequenceStep
{
    protected override void OnEnter()
    {
        if (TaskManager.Instance != null) TaskManager.Instance.ClearTasks();
        Complete();
    }
}
