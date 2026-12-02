using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RealityDirector))]
public class TaskRoller : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float taskChance = 0.05f;
    [SerializeField, Min(1f)] private float maxAnxietyMultiplier = 2f;

    private readonly Dictionary<TaskLogic, RealityRegion> regionOfTask = new Dictionary<TaskLogic, RealityRegion>();

    private TaskManager tasks;
    private RealityDirector director;

    private float CurrentTaskChance => Mathf.Clamp01(taskChance * Mathf.Lerp(1f, maxAnxietyMultiplier, Anxiety));

    private static float Anxiety => AnxietyManager.Instance != null ? AnxietyManager.Instance.NormalizedAnxiety : 0f;

    private void Awake()
    {
        director = GetComponent<RealityDirector>();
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

        if (Random.value < CurrentTaskChance) director.Request(region, RealityLayer.Squizo);
    }

    private void HandleEnded(TaskLogic task)
    {
        if (regionOfTask.TryGetValue(task, out RealityRegion region)) director.Request(region, RealityLayer.Normal);
    }
}
