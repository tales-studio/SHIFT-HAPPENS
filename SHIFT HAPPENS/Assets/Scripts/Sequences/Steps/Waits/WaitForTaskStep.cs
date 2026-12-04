using ShiftHappens.Sequences;
using UnityEngine;

public class WaitForTaskStep : PromptedStep
{
    [SerializeField] private ActivateTaskStep source;

    private TaskManager tasks;

    public TaskLogic Task => source != null ? source.Task : null;
    public bool WasCompleted { get; private set; }

    protected override void BeginWait()
    {
        WasCompleted = false;
        tasks = TaskManager.Instance;
        if (tasks == null || Task == null || !Task.isActive)
        {
            Complete();
            return;
        }

        tasks.OnTaskCompleted += HandleTaskCompleted;
    }

    protected override void EndWait()
    {
        if (tasks != null) tasks.OnTaskCompleted -= HandleTaskCompleted;
        tasks = null;
    }

    private void HandleTaskCompleted(TaskLogic completed)
    {
        if (completed != Task) return;

        WasCompleted = true;
        Complete();
    }
}
