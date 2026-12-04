using ShiftHappens.Sequences;
using UnityEngine;

public class ActivateTaskStep : SequenceStep
{
    [SerializeField] private TaskLogic task;

    public TaskLogic Task => task;

    protected override void OnEnter()
    {
        if (TaskManager.Instance != null) TaskManager.Instance.ForceActivate(task);
        Complete();
    }
}
