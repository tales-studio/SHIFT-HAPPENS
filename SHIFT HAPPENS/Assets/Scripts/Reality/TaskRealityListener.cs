using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RealityDirector))]
public class TaskRealityListener : MonoBehaviour
{
    private TaskManager tasks;
    private RealityDirector director;
    private IRealityPolicy policy;

    private void Awake()
    {
        director = GetComponent<RealityDirector>();
        policy = GetComponent<IRealityPolicy>();
    }

    private void Start()
    {
        tasks = TaskManager.Instance;
        if (tasks == null) return;

        tasks.OnTaskActivated += HandleStarted;
        tasks.OnTaskCompleted += HandleEnded;
        tasks.OnTaskFailed += HandleEnded;
    }

    private void OnDestroy()
    {
        if (tasks == null) return;

        tasks.OnTaskActivated -= HandleStarted;
        tasks.OnTaskCompleted -= HandleEnded;
        tasks.OnTaskFailed -= HandleEnded;
    }

    private void HandleStarted(TaskLogic task)
    {
        SquizoSprite view = ViewOf(task);
        if (view == null || policy == null) return;

        RealityRoom room = director.RoomAt(view.Position);
        if (policy.DecideTask(task, room) == RealityLayer.Squizo) view.SetTaskLayer(RealityLayer.Squizo);
    }

    private void HandleEnded(TaskLogic task)
    {
        SquizoSprite view = ViewOf(task);
        if (view != null) view.ClearTaskLayer();
    }

    private static SquizoSprite ViewOf(TaskLogic task) => task.GetComponentInChildren<SquizoSprite>(true);
}
