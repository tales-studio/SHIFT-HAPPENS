using System;

public interface ITaskEvents
{
    event Action<TaskLogic> OnTaskActivated;
    event Action<TaskLogic> OnTaskCompleted;
    event Action<TaskLogic> OnTaskFailed;
}
