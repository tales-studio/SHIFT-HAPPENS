using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RealityDirector))]
public class TaskRealityListener : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float taskChance = 0.05f;
    [SerializeField, Min(1f)] private float maxAnxietyMultiplier = 2f;

    private TaskManager tasks;
    private GameManager game;
    private RealityDirector director;

    public float CurrentTaskChance => Mathf.Clamp01(taskChance * Mathf.Lerp(1f, maxAnxietyMultiplier, Anxiety));

    private static float Anxiety => AnxietyManager.Instance != null ? AnxietyManager.Instance.NormalizedAnxiety : 0f;

    private void Awake()
    {
        director = GetComponent<RealityDirector>();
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
        if (view == null || director.IsLocked) return;

        if (Random.value < CurrentTaskChance) view.SetTaskLayer(RealityLayer.Squizo);
    }

    private void HandleEnded(TaskLogic task)
    {
        SquizoSprite view = ViewOf(task);
        if (view != null) view.ClearTaskLayer();
    }

    private static SquizoSprite ViewOf(TaskLogic task) => task.GetComponentInChildren<SquizoSprite>(true);
}
