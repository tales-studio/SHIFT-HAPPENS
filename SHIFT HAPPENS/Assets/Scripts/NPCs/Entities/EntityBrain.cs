using System;
using BehaviourAPI.Core;
using UnityEngine;
using UnityEngine.AI;

// Funciones propias comunes a todas las entidades.
[RequireComponent(typeof(NavMeshAgent))]
public abstract class EntityBrain : MonoBehaviour
{
    // Para el sistema de jumpscare
    public static event Action<EntityBrain> OnPlayerCaught;

    // Cualquier ataque (jumpscare o grito del emo). Lo escucha AnxietyManager.
    public static event Action<EntityBrain> OnAttackStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnPlayerCaught = null;
        OnAttackStarted = null;
    }

    // La FSM ha terminado (bool = si llegó a atrapar a Ramón). Lo escucha el controller.
    public event Action<EntityBrain, bool> Finished;

    // Petición de interrupción. EntityBehaviour la convierte en push de la FSM.
    public event Action InterruptRequested;

    [Header("Opcional")]
    [Tooltip("Triggers opcionales: Appear, Attack, Disappear.")]
    [SerializeField] protected Animator animator;
    [SerializeField] protected bool debugLogs = false;

    [Header("Sonidos")]
    [SerializeField] protected SoundId appearSound = SoundId.EntityGrowl;

    [Header("Animaciones")]
    [Tooltip("Clip de jumpscare a pantalla completa (lo reproduce JumpscareScreen). Vacío = sin jumpscare.")]
    [SerializeField] protected AnimationClip jumpscare;

    [Tooltip("Prefab del efecto que se reproduce donde aparece la entidad. Vacío = aparece de golpe.")]
    [SerializeField] protected EntityAppearEffect appearEffect;

    public AnimationClip Jumpscare => jumpscare;
    public bool HasAppearEffect => appearEffect != null;

    // Estructuras de datos de la especificación
    public EntityConfig Config { get; private set; }
    public StudentBrain AssociatedStudent { get; private set; }
    public Player TargetPlayer { get; private set; }
    public bool IsChasing { get; private set; }

    protected NavMeshAgent agent;
    private float timer;
    private float repathTimer;
    private bool caughtPlayer;
    private bool finishNotified;
    private bool frozen;
    private bool stoppedBeforeFreeze;
    private EntityAppearEffect activeEffect;

    public void SetFrozen(bool value)
    {
        if (frozen == value) return;
        frozen = value;

        if (agent != null && agent.isOnNavMesh)
        {
            if (frozen)
            {
                stoppedBeforeFreeze = agent.isStopped;
                agent.isStopped = true;
            }
            else
            {
                agent.isStopped = stoppedBeforeFreeze;
            }
        }

        if (animator != null) animator.speed = frozen ? 0f : 1f;
        if (activeEffect != null) activeEffect.SetPaused(frozen);
    }

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false; // 2D (NavMeshPlus)
        agent.updateUpAxis = false;
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    // Lo llama el HallucinationController justo después de instanciarla
    public virtual void Begin(EntityConfig config, StudentBrain student, Player player)
    {
        Config = config;
        AssociatedStudent = student;
        TargetPlayer = player;

        if (TargetPlayer != null)
            TargetPlayer.OnHiddenChanged += HandlePlayerHiddenChanged;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 1f, agent.areaMask))
            agent.Warp(hit.position);

        // Sin agente hasta que persigue: la evitación del NavMesh la separaba del estudiante
        agent.enabled = false;

        // Con efecto de aparición no se ve hasta que el efecto la "revela"
        if (HasAppearEffect) SetRenderersVisible(false);

        Log("Aparece la entidad de " + (student != null ? student.name : "?"));
    }


    // Aparecer
    public virtual void StartAppear()
    {
        timer = 0f;
        StopMovement();
        SetTrigger("Appear");
        AudioServices.Sfx.PlayAt(appearSound, transform.position);
        PlayEffect(RevealAfterEffect);
    }

    // Mismo efecto para aparecer y desaparecer; onPeak salta con la vaina al máximo
    private void PlayEffect(Action onPeak)
    {
        if (!HasAppearEffect) return;
        if (activeEffect != null) activeEffect.Cancel();

        SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
        activeEffect = EntityAppearEffect.Spawn(appearEffect, GetFeetPosition(body),
            transform, body, onPeak);
    }

    // El efecto nace desde los pies, sea cual sea el pivot del sprite
    private Vector3 GetFeetPosition(SpriteRenderer body)
    {
        // Sin sprite todavía (recién creada) vale el transform: el pivot son los pies
        Vector3 feet = transform.position;
        if (body != null && body.sprite != null)
        {
            Bounds sprite = body.sprite.bounds;
            feet = body.transform.TransformPoint(new Vector3(sprite.center.x, sprite.min.y, 0f));
        }
        return feet;
    }

    // En el frame de revelado: se oculta el estudiante y se ve la entidad
    private void RevealAfterEffect()
    {
        if (this == null) return; // la entidad ya no existe (cierre de escena)
        SetRenderersVisible(true);
        if (Config != null && Config.hidesStudent && AssociatedStudent != null)
            AssociatedStudent.SetVisible(false);
    }

    // Quieta hasta que termina el efecto (se destruye solo al acabar)
    public Status UpdateAppear() => WaitWithEffect(Config.appearDuration);


    // Acechar (opcional): Solo lo usa el sonámbulo.
    public virtual bool UsesWatchState => false;
    public virtual void StartWatch() { }
    public virtual Status UpdateWatch() => Status.Success;
    public virtual void StopWatch() { }
    public virtual bool ShouldStartChase() => true;


    // Perseguir
    public virtual void StartChase()
    {
        IsChasing = true;
        repathTimer = 0f;
        agent.enabled = true;
        agent.speed = Config.chaseSpeed;
        agent.autoBraking = false;
        if (agent.isOnNavMesh) agent.isStopped = false;
    }

    private Vector3 lastTargetPosition;

    public virtual Status UpdateChase()
    {
        if (TargetPlayer == null || !agent.isOnNavMesh) return Status.Running;

        repathTimer -= Time.deltaTime;
        Vector3 target = TargetPlayer.Position;

        // Recalcula si toca por tiempo o si Ramón se ha movido más de medio metro
        if (repathTimer <= 0f || (target - lastTargetPosition).sqrMagnitude > 0.25f)
        {
            repathTimer = Config.repathInterval;
            lastTargetPosition = target;
            agent.SetDestination(target);
        }
        return Status.Running;
    }

    public virtual void StopChase()
    {
        IsChasing = false;
        StopMovement();
    }


    // Percepciones pull
    public float DistanceToPlayer()
    {
        if (TargetPlayer == null) return float.MaxValue;
        return Vector2.Distance(transform.position, TargetPlayer.Position);
    }

    public virtual bool PlayerInAttackRange()
    {
        if (TargetPlayer != null && TargetPlayer.IsHidden) return false;
        return DistanceToPlayer() <= Config.attackRange;
    }

    // Percepción pull de escape. Por defecto: Ramón está escondido.
    // El bully añade la distancia de escape.
    public virtual bool ShouldEscape()
    {
        return TargetPlayer != null && TargetPlayer.IsHidden;
    }


    // Atacar
    public virtual void StartAttack()
    {
        timer = 0f;
        caughtPlayer = true;
        StopMovement();
        SetTrigger("Attack");
        Log("Ataca a Ramón");
        OnAttackStarted?.Invoke(this);
        PerformAttack();
    }

    public Status UpdateAttack() => Wait(AttackDuration);

    // Lo que hace el ataque. Por defecto, el jumpscare.
    protected virtual void PerformAttack()
    {
        OnPlayerCaught?.Invoke(this);
    }

    protected virtual float AttackDuration => Config.attackDuration;


    // Desaparecer
    public virtual void StartDisappear()
    {
        timer = 0f;
        IsChasing = false;
        StopMovement();
        agent.enabled = false; // que nada la empuje mientras desaparece
        SetTrigger("Disappear");
        PlayEffect(HideAfterEffect);
        Log("Desaparece");
    }

    public Status UpdateDisappear() => WaitWithEffect(Config.disappearDuration);

    // Con la vaina al máximo: se oculta la entidad y vuelve el estudiante
    private void HideAfterEffect()
    {
        if (this == null) return;
        SetRenderersVisible(false);
        if (Config != null && Config.hidesStudent && AssociatedStudent != null)
            AssociatedStudent.SetVisible(true);
    }


    // Comunicación

    // Percepciones que interrumpen un estado
    public void Interrupt()
    {
        InterruptRequested?.Invoke();
    }

    // Lo llama EntityBehaviour cuando la FSM sale por su transición de salida
    public void NotifyFinished()
    {
        if (finishNotified) return;
        finishNotified = true;
        Finished?.Invoke(this, caughtPlayer);
    }

    // Si la destruyen sin pasar por la FSM (recarga de escena, Destroy externo),
    // avisa igualmente para que el controller restaure al estudiante.
    protected virtual void OnDestroy()
    {
        if (activeEffect != null) activeEffect.Cancel();

        if (TargetPlayer != null)
            TargetPlayer.OnHiddenChanged -= HandlePlayerHiddenChanged;

        NotifyFinished();
    }

    // Percepción push "Escondido en la taquilla": vale para todas las entidades
    private void HandlePlayerHiddenChanged(bool hidden)
    {
        if (!hidden) return;
        Log("Ramón se ha escondido");
        Interrupt(); // Solo surte efecto en Aparecer, Acechar o Perseguir
    }


    // Utilidades
    protected Status Wait(float duration)
    {
        timer += Time.deltaTime;
        return timer >= duration ? Status.Success : Status.Running;
    }

    private Status WaitWithEffect(float duration)
    {
        Status status = Wait(duration);
        return activeEffect != null ? Status.Running : status;
    }

    protected void StopMovement()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero; // sin inercia: se queda clavada
        }
    }

    protected void SetRenderersVisible(bool visible)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r.GetComponent<EntityAppearEffect>() == null) r.enabled = visible;
        }
    }

    protected void SetTrigger(string trigger)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == trigger && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(p.nameHash);
                return;
            }
        }
    }

    protected void Log(string message)
    {
        if (debugLogs) Debug.Log("[" + name + "] " + message, this);
    }
}
