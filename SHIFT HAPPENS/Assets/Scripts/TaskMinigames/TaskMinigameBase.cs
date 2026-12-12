using UnityEngine;

/// <summary>
/// Shared contract for task minigame screens instantiated by TaskMinigameHost.
/// </summary>
public abstract class TaskMinigameBase : MonoBehaviour
{
    public TaskLogic CurrentTask { get; private set; }

    private TaskMinigameHost host;

    internal void Begin(TaskLogic task, TaskMinigameHost owner)
    {
        CurrentTask = task;
        host = owner;
        OnBegin();
    }

    protected virtual void OnBegin()
    {
    }

    protected void CompleteTask()
    {
        if (host != null)
            host.CompleteCurrentTask(this);
    }

    protected void CancelTask()
    {
        if (host != null)
            host.CancelCurrentTask(this);
    }
}
