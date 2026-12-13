using System;
using UnityEngine;

public class AnxietyManager : MonoBehaviour, IAnxietySource
{
    public static AnxietyManager Instance { get; private set; }

    [SerializeField] private float anxietyAmmount;

    private float maxAnxiety = 100f;
    [SerializeField] private float activeTaskAnxiety = 1f;
    [SerializeField] private float noTasksDecay = 5f;

    [Header("Pulso")]
    [SerializeField] private float minBpm = 60f;
    [SerializeField] private float maxBpm = 180f;

    [Header("Zonas seguras")]
    [Tooltip("Multiplica la subida por tareas mientras Ramón está en una zona segura. 0 = no sube.")]
    [SerializeField, Range(0f, 1f)] private float safeZoneRiseMultiplier = 0.4f;

    public float NormalizedAnxiety
    {
        get
        {
            return anxietyAmmount / maxAnxiety;
        }
    }

    // BPM real: lo usan la Sombra y la UI
    public float CurrentBpm => Mathf.Lerp(minBpm, maxBpm, NormalizedAnxiety);

    public bool IsPlayerInSafeZone => Player.Instance != null && SafeZone.Contains(Player.Instance.Position);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        UIServices.Register(this);
    }
    private void Start()
    {
        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.OnTaskCompleted += HandleTaskCompleted;
            TaskManager.Instance.OnTaskFailed += HandleTaskFailed;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
        }

        // Los sustos de las entidades suben la ansiedad
        EntityBrain.OnAttackStarted += HandleEntityAttack;
    }

    private void OnDestroy()
    {
        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.OnTaskCompleted -= HandleTaskCompleted;
            TaskManager.Instance.OnTaskFailed -= HandleTaskFailed;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }

        EntityBrain.OnAttackStarted -= HandleEntityAttack;

        if (Instance == this)
        {
            UIServices.Unregister(this);
            Instance = null;
        }
    }

    private void Update()
    {
        if (!IsAnxietyActive()) return;

        int activeTasks = TaskManager.Instance.ActiveTaskCount;

        if (activeTasks > 0)
        {
            float rise = activeTaskAnxiety * activeTasks * Time.deltaTime;

            // En la luz sube más despacio, pero sigue subiendo: el peligro sigue ahí
            if (IsPlayerInSafeZone) rise *= safeZoneRiseMultiplier;

            IncreaseAnxiety(rise);
        }
        else
        {
            DecreaseAnxiety(noTasksDecay * Time.deltaTime);
        }
    }

    // Reinicio del Outbreak (la fase no cambia, así que no salta HandlePhaseChanged)
    public void ResetAnxiety()
    {
        anxietyAmmount = 0f;
    }

    private bool IsAnxietyActive()
    {
        return GameManager.Instance != null && GameManager.Instance.IsShiftRunning;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        ResetAnxiety();
    }

    private void HandleEntityAttack(EntityBrain entity)
    {
        if (!IsAnxietyActive() || entity == null || entity.Config == null) return;
        IncreaseAnxiety(entity.Config.anxietyOnAttack);
    }

    private void HandleTaskFailed(TaskLogic logic)
    {
        if (!IsAnxietyActive()) return;
        IncreaseAnxiety(logic.Data.anxietyOnFail);
    }

    private void HandleTaskCompleted(TaskLogic logic)
    {
        if (!IsAnxietyActive()) return;
        DecreaseAnxiety(logic.Data.reliefOnComplete);
    }

    private void IncreaseAnxiety(float ammount)
    {
        anxietyAmmount = Mathf.Clamp(anxietyAmmount + ammount, 0f, maxAnxiety);
    }

    private void DecreaseAnxiety(float ammount)
    {
        anxietyAmmount = Mathf.Clamp(anxietyAmmount - ammount, 0f, maxAnxiety);
    }


}
