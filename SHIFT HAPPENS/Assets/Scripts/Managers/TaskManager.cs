using System.Collections.Generic;
using System;
using ShiftHappens.Sequences;
using UnityEngine;

public class TaskManager : MonoBehaviour, ITaskEvents, ISnapshotSource
{
    public static TaskManager Instance { get; private set; }

    [SerializeField] private float firstTaskDelay;
    [SerializeField] private float minSpawnInterval;
    [SerializeField] private float maxSpawnInterval;
    [SerializeField] private int maxActiveTasks;

    private readonly List<TaskLogic> allTasks = new List<TaskLogic>();

    private float spawnTimer;

    private readonly List<TaskLogic> candidates = new List<TaskLogic>();

    public event Action<TaskLogic> OnTaskActivated;
    public event Action<TaskLogic> OnTaskCompleted;
    public event Action<TaskLogic> OnTaskFailed;
    public event Action<TaskLogic> OnTaskCleared;
    public event Action<TaskLogic> OnTaskRestored;

    public int ActiveTaskCount
    {
        get
        {
            int count = 0;
            foreach (TaskLogic logic in allTasks)
            {
                if (logic.isActive)
                {
                    count++;
                }
            }
            return count;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        UIServices.Register(this);
        spawnTimer = firstTaskDelay;
    }

    private void OnDestroy()
    {
        UIServices.Unregister(this);
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsShiftRunning) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        spawnTimer = UnityEngine.Random.Range(minSpawnInterval, maxSpawnInterval);
        TrySpawnRandomTask();

    }

    public void Register(TaskLogic logic)
    {
        if (!allTasks.Contains(logic))
        {
            allTasks.Add(logic);
        }
    }

    public void Unregister(TaskLogic logic)
    {
        allTasks.Remove(logic);
    }

    public void ClearTasks()
    {
        ResetAll();
        spawnTimer = firstTaskDelay;
    }

    public ISnapshot Capture() => new Snapshot(this);

    private void ResetAll()
    {
        foreach (TaskLogic logic in allTasks)
        {
            Clear(logic);
        }
    }

    private void Clear(TaskLogic logic)
    {
        bool wasActive = logic.isActive;
        logic.ResetTask();
        if (wasActive) OnTaskCleared?.Invoke(logic);
    }

    private void Restore(TaskLogic logic, float remaining, string activatedAt)
    {
        if (logic == null) return;

        logic.Restore(remaining, activatedAt);
        OnTaskRestored?.Invoke(logic);
    }

    private static string CurrentTime()
    {
        IClockSource clock = UIServices.Clock;
        return clock != null ? clock.TimeString : string.Empty;
    }

    public void ReportCompleted(TaskLogic taskLogic)
    {
        OnTaskCompleted?.Invoke(taskLogic);
    }

    public void ReportFailed(TaskLogic taskLogic)
    {
        OnTaskFailed?.Invoke(taskLogic);
    }

    public bool TryActivate(TaskLogic task, bool force = false)
    {
        if (task == null || task.Data == null || task.isActive) return false;
        if (GameManager.Instance != null && !GameManager.Instance.IsShiftRunning) return false;
        if (!force && UnityEngine.Random.value > task.Data.spawnChance) return false;

        ActivateTask(task);
        return true;
    }

    public bool ForceActivate(TaskLogic task)
    {
        if (task == null || task.Data == null || task.isActive) return false;

        ActivateTask(task);
        return true;
    }

    private void TrySpawnRandomTask()
    {
        int activeCount = 0;
        candidates.Clear();

        foreach (TaskLogic logic in allTasks)
        {
            if (logic.isActive)
            {
                activeCount++;
            }
            else if (logic.CanSpawnRandomly)
            {
                candidates.Add(logic);
            }
        }
        if (activeCount >= maxActiveTasks || candidates.Count == 0) return;

        TaskLogic chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        ActivateTask(chosen);
    }

    private void ActivateTask(TaskLogic task)
    {
        task.Activate(CurrentTime());
        OnTaskActivated?.Invoke(task);
    }

    private sealed class Snapshot : ISnapshot
    {
        private readonly TaskManager manager;
        private readonly float spawnTimer;
        private readonly List<SavedTask> active = new List<SavedTask>();

        public Snapshot(TaskManager manager)
        {
            this.manager = manager;
            spawnTimer = manager.spawnTimer;

            foreach (TaskLogic logic in manager.allTasks)
            {
                if (logic.isActive) active.Add(new SavedTask(logic));
            }
        }

        public void Restore()
        {
            if (manager == null) return;

            manager.ResetAll();
            foreach (SavedTask saved in active)
            {
                manager.Restore(saved.Task, saved.RemainingTime, saved.ActivatedAt);
            }
            manager.spawnTimer = spawnTimer;
        }
    }

    private readonly struct SavedTask
    {
        public readonly TaskLogic Task;
        public readonly float RemainingTime;
        public readonly string ActivatedAt;

        public SavedTask(TaskLogic task)
        {
            Task = task;
            RemainingTime = task.remainingTime;
            ActivatedAt = task.ActivatedAt;
        }
    }

}
