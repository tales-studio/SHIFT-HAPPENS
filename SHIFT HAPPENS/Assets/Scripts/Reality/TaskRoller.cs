using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RealityDirector))]
public class TaskRoller : MonoBehaviour
{
    private const float StepEpsilon = 0.0001f;

    [SerializeField, Min(1)] private int bagSize = 20;
    [SerializeField, Min(0)] private int squizoSlots = 1;
    [SerializeField, Range(0.05f, 1f)] private float anxietyPerExtraSlot = 1f;

    private readonly Dictionary<TaskLogic, RealityRegion> regionOfTask = new Dictionary<TaskLogic, RealityRegion>();

    private ShuffleBag<int> outcomes;
    private TaskManager tasks;
    private RealityDirector director;

    private int SquizoSlotsNow => Mathf.Min(squizoSlots + Mathf.FloorToInt(Anxiety / anxietyPerExtraSlot + StepEpsilon), bagSize);

    private static float Anxiety => AnxietyManager.Instance != null ? AnxietyManager.Instance.NormalizedAnxiety : 0f;

    private void Awake()
    {
        director = GetComponent<RealityDirector>();
        outcomes = new ShuffleBag<int>(Slots(bagSize));
    }

    private static IEnumerable<int> Slots(int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return i;
        }
    }

    private void Start()
    {
        foreach (TaskLogic task in FindObjectsByType<TaskLogic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            AddRegion(task);
        }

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

    private void AddRegion(TaskLogic task)
    {
        SquizoSprite[] views = task.GetComponentsInChildren<SquizoSprite>(true);
        if (views.Length == 0) return;

        List<Rect> shapes = new List<Rect>();
        foreach (SquizoSprite view in views)
        {
            shapes.Add(view.WorldBounds());
        }

        RealityRegion region = new RealityRegion(task.name, shapes);
        regionOfTask[task] = region;
        director.AddRegion(region, views);
    }

    private void HandleStarted(TaskLogic task)
    {
        if (director.IsLocked || !regionOfTask.TryGetValue(task, out RealityRegion region)) return;

        if (DrawSquizo()) director.Request(region, RealityLayer.Squizo);
    }

    private bool DrawSquizo()
    {
        if (!outcomes.TryGetNext(_ => true, out int slot)) return false;

        outcomes.MarkUsed(slot);
        return slot < SquizoSlotsNow;
    }

    private void HandleEnded(TaskLogic task)
    {
        if (regionOfTask.TryGetValue(task, out RealityRegion region)) director.Request(region, RealityLayer.Normal);
    }
}
