using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BlackoutLights))]
public class RestoreLightsOnTask : MonoBehaviour
{
    [SerializeField] private TaskData task;

    private BlackoutLights lights;
    private TaskManager tasks;

    private void Awake()
    {
        lights = GetComponent<BlackoutLights>();
    }

    private void Start()
    {
        tasks = TaskManager.Instance;
        if (tasks != null) tasks.OnTaskCompleted += HandleTaskCompleted;
    }

    private void OnDestroy()
    {
        if (tasks != null) tasks.OnTaskCompleted -= HandleTaskCompleted;
    }

    private void HandleTaskCompleted(TaskLogic completed)
    {
        if (task == null || completed.Data != task) return;

        lights.Restore();
        if (GameManager.Instance != null) GameManager.Instance.StartOutbreak();
    }
}
