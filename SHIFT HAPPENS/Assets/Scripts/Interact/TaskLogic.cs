using System;
using UnityEngine;
using UnityEngine.Events;

public class TaskLogic : MonoBehaviour
{
    [SerializeField] private TaskData task;
    [SerializeField] private bool canSpawnRandomly = true;
    [SerializeField] private TaskMinigameBase minigamePrefab;

    private InteractableObject interactable;

    public event Action<bool> ActiveChanged;

    public TaskData Data => task;
    public bool isActive { get; private set; }
    public bool CanSpawnRandomly => canSpawnRandomly;
    public float remainingTime { get; private set; }
    public string ActivatedAt { get; private set; } = string.Empty;
    public float NormalizedTime
    {
        get
        {
            if (task == null || task.expirationSeconds <= 0f) 
                return 1f;
            else
                return Mathf.Clamp01(remainingTime / task.expirationSeconds);
        }
    }
    private void Awake()
    {
        interactable = GetComponent<InteractableObject>();
        interactable.SetCanInteract(false);
    }

    private void SetActiveState(bool active)
    {
        isActive = active;
        ActiveChanged?.Invoke(active);
    }

    private void Start()
    {
        interactable.onInteract.AddListener(HandleInteraction);
        TaskManager.Instance.Register(this);
    }

    private void OnDestroy()
    {
        if (interactable != null)
        {
            interactable.onInteract.RemoveListener(HandleInteraction);
        }
        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.Unregister(this);
        }
    }

    private void HandleInteraction()
    {
        if (minigamePrefab == null)
        {
            Complete();
            return;
        }

        TaskMinigameHost host = TaskMinigameHost.Instance;
        if (host == null)
        {
            Debug.LogError($"{name}: a minigame prefab is assigned, but no TaskMinigameHost exists in the scene.", this);
            return;
        }

        host.Open(this, minigamePrefab);
    }

    private void Update()
    {
        if (!isActive || task.expirationSeconds <= 0f) return;
        if (GameManager.Instance == null || !GameManager.Instance.IsShiftRunning) return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f) 
            Fail();
    }

    public void Activate(string activatedAt)
    {
        if (isActive || task == null) return;

        Begin(task.expirationSeconds, activatedAt);
        Debug.Log(task.name);
    }

    public void Restore(float remaining, string activatedAt)
    {
        if (isActive || task == null) return;

        Begin(remaining, activatedAt);
    }

    private void Begin(float remaining, string activatedAt)
    {
        remainingTime = remaining;
        ActivatedAt = activatedAt;
        interactable.SetCanInteract(true);
        SetActiveState(true);
    }

    public void Complete()
    {
        if (!isActive) return;

        interactable.SetCanInteract(false);
        SetActiveState(false);
        AudioServices.Sfx.PlayAt(task.completeSound, transform.position);
        TaskManager.Instance.ReportCompleted(this);
    }

    private void Fail()
    {
        interactable.SetCanInteract(false);
        SetActiveState(false);
        TaskManager.Instance.ReportFailed(this);
    }


    public void ResetTask()
    {
        remainingTime = 0f;
        interactable.SetCanInteract(false);
        SetActiveState(false);
    }
}
