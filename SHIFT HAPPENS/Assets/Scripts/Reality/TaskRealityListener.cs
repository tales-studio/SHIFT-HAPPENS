using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RealityDirector))]
public class TaskRealityListener : MonoBehaviour
{
    private TaskManager tasks;
    private GameManager game;
    private RealityDirector director;
    private IRealityPolicy policy;

    private void Awake()
    {
        director = GetComponent<RealityDirector>();
        policy = GetComponent<IRealityPolicy>();
    }

    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.OnPhaseChanged += HandlePhaseChanged;

        tasks = TaskManager.Instance;
        if (tasks == null) return;

        tasks.OnTaskActivated += HandleStarted;
        tasks.OnTaskCompleted += HandleEnded;
        tasks.OnTaskFailed += HandleEnded;
    }

    private void OnDestroy()
    {
        if (game != null) game.OnPhaseChanged -= HandlePhaseChanged;
        if (tasks == null) return;

        tasks.OnTaskActivated -= HandleStarted;
        tasks.OnTaskCompleted -= HandleEnded;
        tasks.OnTaskFailed -= HandleEnded;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Normal || phase == GamePhase.Tutorial) ClearAllTaskLayers();
    }

    private static void ClearAllTaskLayers()
    {
        foreach (IRealityView view in RealityViews.All)
        {
            if (view is SquizoSprite squizoView) squizoView.ClearTaskLayer();
        }
    }

    private void HandleStarted(TaskLogic task)
    {
        SquizoSprite view = ViewOf(task);
        if (view == null || policy == null || director.IsLocked) return;

        RealityRegion room = director.RegionAt(view.Position);
        if (policy.DecideTask(task, room) == RealityLayer.Squizo) view.SetTaskLayer(RealityLayer.Squizo);
    }

    private void HandleEnded(TaskLogic task)
    {
        SquizoSprite view = ViewOf(task);
        if (view != null) view.ClearTaskLayer();
    }

    private static SquizoSprite ViewOf(TaskLogic task) => task.GetComponentInChildren<SquizoSprite>(true);
}
