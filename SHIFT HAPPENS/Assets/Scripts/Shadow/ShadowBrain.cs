using System;
using BehaviourAPI.Core;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using UnityEngine;
using UnityEngine.AI;

// Estado y funciones de la Sombra. ShadowBehaviour monta las FSM
// con la BehaviourAPI y sus nodos llaman a estas funciones.
[RequireComponent(typeof(NavMeshAgent))]
public class ShadowBrain : MonoBehaviour
{
    private const int MaxPointTries = 20;
    private const int SpawnPointTries = 60;
    private const float SpawnScreenMargin = 1.5f;  // holgura alrededor de la cámara
    private const float SpawnExtraRadius = 20f;    // cuánto más allá de la pantalla busca
    private const float SpawnRetryInterval = 0.5f;

    // Para el sistema de jumpscare (igual que EntityBrain.OnPlayerCaught)
    public static event Action<ShadowBrain> OnPlayerCaught;

    // Fin del susto: lo escucha OutbreakRestart para reiniciar la fase
    public event Action RestartRequested;

    [SerializeField] private ShadowConfig config;

    [Header("Opcional")]
    [Tooltip("Triggers opcionales: Appear, Scare.")]
    [SerializeField] private Animator animator;
    [SerializeField] private bool playAppearSound = true;
    [SerializeField] private SoundId appearSound = SoundId.EntityGrowl;
    [SerializeField] private bool playScareSound = true;
    [SerializeField] private SoundId scareSound = SoundId.EntityStridentScream;
    [SerializeField] private bool debugLogs = false;

    [Header("Animaciones")]
    [Tooltip("Jumpscare a pantalla completa cuando atrapa a Ramón (lo reproduce JumpscareScreen). Vacío = sin jumpscare.")]
    [SerializeField] private AnimationClip jumpscare;
    public AnimationClip Jumpscare => jumpscare;

    [Tooltip("Animaciones (sprites) a partir del nivel 2. Vacío = siempre las del nivel 1.")]
    [SerializeField] private RuntimeAnimatorController level2Controller;
    private RuntimeAnimatorController level1Controller;

    // Estructuras de datos
    public ShadowConfig Config => config;
    public int CurrentLevel { get; private set; }   // 0 = sin nivel (Inactiva, Ausente, Asustando)
    public bool IsChasing { get; private set; }
    public bool IsVisible { get; private set; } = true;

    private NavMeshAgent agent;
    private Player player;
    private Renderer[] renderers;
    private NavMeshPath path;

    private float stateTimer;       // temporizador del estado actual
    private float pointTimer;       // cuándo cambiar de punto de búsqueda
    private float repathTimer;
    private Vector3 lastSeenPosition;
    private Vector3 lastChaseTarget;
    private Vector3 prowlCenter;
    private float absentUntil;      // ausente tras un cambio de planta
    private float nextSpawnTry;
    private bool restartSent;
    private bool playerLocked;
    private bool frozen;
    private bool stoppedBeforeFreeze;

    // ==================================================================
    // Unity
    // ==================================================================
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false; // 2D (NavMeshPlus)
        agent.updateUpAxis = false;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) level1Controller = animator.runtimeAnimatorController;
        renderers = GetComponentsInChildren<Renderer>(true);
        path = new NavMeshPath();

        if (config == null) Debug.LogError(name + ": ShadowBrain sin ShadowConfig.", this);
    }

    private void Start()
    {
        player = Player.Instance;
        if (player != null) player.Teleporter.OnTeleportStarted += HandlePlayerTeleport;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, agent.areaMask))
            agent.Warp(hit.position);
    }

    private void OnDestroy()
    {
        if (player != null) player.Teleporter.OnTeleportStarted -= HandlePlayerTeleport;
        UnlockPlayer();
    }

    // ==================================================================
    // PERCEPCIONES (pull): las comprueban las transiciones cada frame
    // ==================================================================

    // BPM actual
    public float CurrentBpm => AnxietyManager.Instance != null ? AnxietyManager.Instance.CurrentBpm : 0f;

    // Outbreak iniciado (y el turno no está en pausa)
    public bool IsOutbreakRunning =>
        GameManager.Instance != null &&
        GameManager.Instance.CurrentPhase == GamePhase.Outbreak &&
        GameManager.Instance.IsShiftRunning;

    // Nivel que corresponde al BPM, sin margen (para reaparecer)
    public int LevelForBpm()
    {
        float bpm = CurrentBpm;
        if (bpm >= config.thresholdL3) return 3;
        if (bpm >= config.thresholdL2) return 2;
        return 1;
    }

    // Subir: en cuanto se supera el umbral
    public bool ShouldRaiseTo(int level) => CurrentBpm >= Threshold(level);

    // Bajar: con margen y nunca en mitad de una persecución
    public bool ShouldLowerFrom(int level) => !IsChasing && CurrentBpm < Threshold(level) - config.margin;

    // Ramón en zona segura, cambiando de planta o recién cambiado
    public bool ShouldBeAbsent()
    {
        if (player == null) return true;
        if (Time.time < absentUntil || player.Teleporter.IsTeleporting) return true;
        return SafeZone.Contains(player.Position);
    }

    // Inactiva → Nivel 1
    public bool CanActivate() => IsOutbreakRunning && stateTimer >= config.activationDelay && !ShouldBeAbsent();

    // Ausente → nivel que toque según el BPM
    public bool CanReappearAt(int level) =>
        stateTimer >= config.reappearDelay && !ShouldBeAbsent() && LevelForBpm() == level;

    // Jugador detectado
    public bool SeesPlayer(int level)
    {
        if (!IsVisible || !IsPlayerReachable()) return false;
        if (DistanceToPlayer() > Settings(level).detectionRadius) return false;
        return !config.requireLineOfSight || HasLineOfSight();
    }

    // Jugador perdido: escondido, en otra planta o demasiado lejos
    public bool LostPlayer(int level) => !IsPlayerReachable() || DistanceToPlayer() > Settings(level).loseRadius;

    // Escondido en la taquilla
    public bool PlayerHidden() => player != null && player.IsHidden;

    // Jugador alcanzado
    public bool HasCaughtPlayer() => IsVisible && IsPlayerReachable() && DistanceToPlayer() <= config.catchRadius;

    public float DistanceToPlayer() =>
        player == null ? float.MaxValue : Vector2.Distance(transform.position, player.Position);

    // ==================================================================
    // ACCIONES DE LA FSM DE NIVELES
    // ==================================================================

    // Inactiva: invisible hasta que empieza el Outbreak (o tras el reinicio)
    public void StartInactive()
    {
        stateTimer = 0f;
        CurrentLevel = 0;
        IsChasing = false;
        StopMoving();
        SetVisible(false);
        Log("Inactiva");
    }

    public Status UpdateInactive()
    {
        stateTimer += Time.deltaTime;
        return Status.Running;
    }

    // Ausente: Ramón está en la luz o ha cambiado de planta
    public void StartAbsent()
    {
        stateTimer = 0f;
        CurrentLevel = 0;
        IsChasing = false;
        StopMoving();
        SetVisible(false);
        Log("Ausente");
    }

    public Status UpdateAbsent()
    {
        stateTimer += Time.deltaTime;
        return Status.Running;
    }

    // Asustando: jumpscare y, al terminar, se pide el reinicio del Outbreak
    public void StartScare()
    {
        stateTimer = 0f;
        restartSent = false;
        CurrentLevel = 0;
        IsChasing = false;
        StopMoving();
        LockPlayer();
        SetTrigger("Scare");
        PlaySound(playScareSound, scareSound);
        Log("Atrapa a Ramón");
        OnPlayerCaught?.Invoke(this);
    }

    public Status UpdateScare()
    {
        stateTimer += Time.deltaTime;
        if (stateTimer < config.scareDuration) return Status.Running;

        if (!restartSent)
        {
            restartSent = true;
            if (RestartRequested != null) RestartRequested.Invoke();
            else UnlockPlayer(); // Sin OutbreakRestart en escena: al menos no deja a Ramón bloqueado
        }
        return Status.Success;
    }

    // Lo llama ShadowBehaviour.ResetShadow durante el reinicio
    public void ResetForRestart()
    {
        UnlockPlayer();
        absentUntil = 0f;
        restartSent = false;
        StopMoving();
        SetVisible(false);
    }

    // ==================================================================
    // ACCIONES DE LAS SUB-FSM (reciben el nivel en el que se ejecutan)
    // ==================================================================

    // Nivel 1 · Deambular (Wander): puntos alrededor de la propia Sombra
    public void StartWander(int level)
    {
        BeginLevelState(level);
        StartMoving(Settings(level).moveSpeed);
        pointTimer = 0f;
    }

    public Status UpdateWander(int level)
    {
        ShadowLevelSettings s = Settings(level);
        return SearchLoop(transform.position, s.searchRadius, s.searchInterval, OwnFloor(), true);
    }

    // Nivel 1 · Observar: se queda a distancia mirando a Ramón, sin atacar
    public void StartObserve(int level)
    {
        BeginLevelState(level);
        StartMoving(Settings(level).moveSpeed);
        repathTimer = 0f;
    }

    public Status UpdateObserve()
    {
        if (player == null) return Status.Running;

        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f) return Status.Running;
        repathTimer = config.repathInterval;

        Vector3 away = transform.position - player.Position;
        if (away.sqrMagnitude < 0.0001f) away = Vector3.up;
        MoveToNearest(player.Position + away.normalized * config.observeDistance);
        return Status.Running;
    }

    // Nivel 2 · Buscar en planta (SearchVague): puntos amplios alrededor de Ramón
    public void StartSearchVague(int level)
    {
        BeginLevelState(level);
        StartMoving(Settings(level).moveSpeed);
        pointTimer = 0f;
    }

    public Status UpdateSearchVague(int level)
    {
        if (player == null) return Status.Running;
        ShadowLevelSettings s = Settings(level);
        return SearchLoop(player.Position, s.searchRadius, s.searchInterval, PlayerFloor(), true);
    }

    // Nivel 3 · Rastrear (SearchActively): punto cercano a Ramón, recalculado a menudo
    public void StartSearchActively(int level)
    {
        BeginLevelState(level);
        StartMoving(Settings(level).moveSpeed);
        pointTimer = 0f;
    }

    public Status UpdateSearchActively(int level)
    {
        if (player == null) return Status.Running;
        ShadowLevelSettings s = Settings(level);
        return SearchLoop(player.Position, s.searchRadius, s.searchInterval, PlayerFloor(), false);
    }

    // Niveles 2 y 3 · Perseguir (Chase)
    public void StartChase(int level)
    {
        BeginLevelState(level);
        IsChasing = true;
        StartMoving(Settings(level).chaseSpeed);
        agent.autoBraking = false;
        repathTimer = 0f;
        Log("Persigue (nivel " + level + ")");
    }

    public Status UpdateChase()
    {
        if (player == null || !agent.isOnNavMesh) return Status.Running;

        Vector3 target = player.Position;
        lastSeenPosition = target;

        // Recalcula si toca por tiempo o si Ramón se ha movido más de medio metro
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f || (target - lastChaseTarget).sqrMagnitude > 0.25f)
        {
            repathTimer = config.repathInterval;
            lastChaseTarget = target;
            agent.SetDestination(target);
        }
        return Status.Running;
    }

    public void StopChase()
    {
        IsChasing = false;
        StopMoving();
    }

    // Nivel 2 · Investigar: va a la última posición conocida y espera
    public void StartInvestigate(int level)
    {
        BeginLevelState(level);
        StartMoving(Settings(level).moveSpeed);
        stateTimer = 0f;
        MoveToNearest(lastSeenPosition);
    }

    public Status UpdateInvestigate()
    {
        if (!HasArrived()) return Status.Running;

        stateTimer += Time.deltaTime;
        return stateTimer >= config.investigateWait ? Status.Success : Status.Running;
    }

    // Nivel 3 · Rondar taquilla: recorre un anillo amplio alrededor de donde se escondió
    public void StartProwl(int level)
    {
        BeginLevelState(level);
        StartMoving(Settings(level).moveSpeed);
        stateTimer = 0f;
        pointTimer = 0f;
        prowlCenter = player != null ? player.Position : transform.position;
        Log("Ronda la taquilla");
    }

    public Status UpdateProwl()
    {
        stateTimer += Time.deltaTime;
        pointTimer -= Time.deltaTime;

        if (pointTimer <= 0f || HasArrived())
        {
            pointTimer = config.prowlPointInterval;
            float r = config.prowlRadius;
            if (TryRandomPoint(prowlCenter, r * 0.6f, r, FloorAt(prowlCenter), IsReachableFromHere, out Vector3 point))
                MoveTo(point);
        }

        return stateTimer >= config.prowlDuration ? Status.Success : Status.Running;
    }

    public void StopMoving()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    // ==================================================================
    // Congelar (pausa del turno, secuencias)
    // ==================================================================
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
    }

    // ==================================================================
    // Internos
    // ==================================================================
    private ShadowLevelSettings Settings(int level) => config.GetLevel(level);

    private float Threshold(int level) => level >= 3 ? config.thresholdL3 : config.thresholdL2;

    // Al entrar en un estado de nivel: fija el nivel y, si venía invisible, reaparece
    // Cada nivel tiene su aspecto: se cambia el controller del Animator
    private void UpdateLevelSprites(int level)
    {
        if (animator == null || level2Controller == null) return;
        RuntimeAnimatorController wanted = level >= 2 ? level2Controller : level1Controller;
        if (wanted != null && animator.runtimeAnimatorController != wanted)
            animator.runtimeAnimatorController = wanted;
    }

    private void BeginLevelState(int level)
    {
        CurrentLevel = level;
        UpdateLevelSprites(level);
        if (!IsVisible) Reappear(level);
    }

    // Mismo bucle para los tres algoritmos de búsqueda; cambian el centro, el radio y el ritmo
    private Status SearchLoop(Vector3 center, float radius, float interval, FloorId floor, bool changeOnArrival)
    {
        pointTimer -= Time.deltaTime;

        if (pointTimer <= 0f || (changeOnArrival && HasArrived()))
        {
            pointTimer = interval;
            if (TryRandomPoint(center, 0f, radius, floor, IsReachableFromHere, out Vector3 point))
                MoveTo(point);
        }
        return Status.Running;
    }

    // Si al entrar en el nivel no había sitio fuera de cámara, lo sigue intentando
    public void RetryAppear()
    {
        if (!IsVisible && CurrentLevel > 0 && Time.time >= nextSpawnTry) Reappear(CurrentLevel);
    }

    // Reaparece en la planta de Ramón y siempre fuera de cámara.
    // Si no encuentra sitio se queda invisible y RetryAppear vuelve a probar.
    private void Reappear(int level)
    {
        nextSpawnTry = Time.time + SpawnRetryInterval;

        if (player != null)
        {
            if (!TrySpawnPoint(Settings(level).spawnDistance, out Vector3 point)) return;
            agent.Warp(point);
        }

        SetVisible(true);
        SetTrigger("Appear");
        PlaySound(playAppearSound, appearSound);
        Log("Aparece en el nivel " + level);
    }

    // El punto alcanzable fuera de cámara más cercano a Ramón (como poco a la distancia del nivel)
    private bool TrySpawnPoint(float distance, out Vector3 best)
    {
        Vector3 center = player.Position;
        Vector3 playerPoint = PlayerOnNavMesh();
        FloorId floor = PlayerFloor();
        float minRadius = distance * 0.7f;
        float maxRadius = distance + SpawnExtraRadius;
        float bestSqr = float.MaxValue;
        best = center;

        for (int i = 0; i < SpawnPointTries; i++)
        {
            Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
            Vector3 candidate = center + (Vector3)(direction * UnityEngine.Random.Range(minRadius, maxRadius));

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, agent.areaMask)) continue;
            float sqr = (hit.position - center).sqrMagnitude;
            if (sqr >= bestSqr) continue;
            if (!IsOnFloor(hit.position, floor) || SafeZone.Contains(hit.position)) continue;
            if (IsOnScreen(hit.position) || !IsReachable(hit.position, playerPoint)) continue;

            best = hit.position;
            bestSqr = sqr;
        }
        return bestSqr < float.MaxValue;
    }

    // Busca un punto aleatorio del NavMesh en un anillo, en la planta pedida y fuera de zonas seguras
    private bool TryRandomPoint(Vector3 center, float minRadius, float maxRadius, FloorId floor,
        Func<Vector3, bool> accept, out Vector3 point)
    {
        for (int i = 0; i < MaxPointTries; i++)
        {
            Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
            if (direction == Vector2.zero) direction = Vector2.up;

            float distance = UnityEngine.Random.Range(minRadius, maxRadius);
            Vector3 candidate = center + (Vector3)(direction * distance);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, agent.areaMask)) continue;
            if (!IsOnFloor(hit.position, floor)) continue;
            if (SafeZone.Contains(hit.position)) continue;
            if (accept != null && !accept(hit.position)) continue;

            point = hit.position;
            return true;
        }

        point = center;
        return false;
    }

    private void StartMoving(float speed)
    {
        agent.speed = speed;
        agent.autoBraking = true;
        if (agent.isOnNavMesh) agent.isStopped = false;
    }

    private void MoveTo(Vector3 point)
    {
        if (!agent.isOnNavMesh) return;
        agent.isStopped = false;
        agent.SetDestination(point);
    }

    private void MoveToNearest(Vector3 point)
    {
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, 1.5f, agent.areaMask))
            MoveTo(hit.position);
    }

    private bool HasArrived()
    {
        if (!agent.isOnNavMesh || agent.pathPending) return false;
        return !agent.hasPath || agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.3f);
    }

    private bool IsReachableFromHere(Vector3 point) => IsReachable(transform.position, point);

    private bool IsReachable(Vector3 from, Vector3 to) =>
        NavMesh.CalculatePath(from, to, agent.areaMask, path) && path.status == NavMeshPathStatus.PathComplete;

    // Sin paredes en medio: los bordes del NavMesh hacen de paredes
    private bool HasLineOfSight() => !NavMesh.Raycast(transform.position, PlayerOnNavMesh(), out _, agent.areaMask);

    private Vector3 PlayerOnNavMesh()
    {
        if (player == null) return transform.position;
        return NavMesh.SamplePosition(player.Position, out NavMeshHit hit, 1.5f, agent.areaMask)
            ? hit.position
            : player.Position;
    }

    private bool IsPlayerReachable() => player != null && !player.IsHidden && FloorAt(transform.position) == PlayerFloor();

    private FloorId FloorAt(Vector3 position) =>
        LocationServices.IsAvailable ? LocationServices.Map.FloorNear(position) : FloorId.None;

    private FloorId OwnFloor() => FloorAt(transform.position);

    private FloorId PlayerFloor() => player != null ? FloorAt(player.Position) : FloorId.None;

    private bool IsOnFloor(Vector3 position, FloorId floor) => floor == FloorId.None || FloorAt(position) == floor;

    // ¿Se vería algo de la Sombra si estuviera en ese punto?
    private bool IsOnScreen(Vector3 position)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;

        float depth = Mathf.Abs(cam.transform.position.z - position.z);
        Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));

        // Lo que ocupan sus sprites alrededor del pivote
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer r in renderers)
        {
            if (r != null) bounds.Encapsulate(r.bounds);
        }
        Vector3 low = position + (bounds.min - transform.position);
        Vector3 high = position + (bounds.max - transform.position);

        return high.x > min.x - SpawnScreenMargin && low.x < max.x + SpawnScreenMargin &&
               high.y > min.y - SpawnScreenMargin && low.y < max.y + SpawnScreenMargin;
    }

    // Percepción push: Ramón cambia de planta (escaleras o PlacePlayerStep)
    private void HandlePlayerTeleport()
    {
        absentUntil = Time.time + config.reappearDelay;
    }

    private void LockPlayer()
    {
        if (player == null || playerLocked) return;
        player.Movement.AddLock(this);
        playerLocked = true;
    }

    private void UnlockPlayer()
    {
        if (player == null || !playerLocked) return;
        player.Movement.RemoveLock(this);
        playerLocked = false;
    }

    private void SetVisible(bool visible)
    {
        IsVisible = visible;
        foreach (Renderer r in renderers)
        {
            if (r != null) r.enabled = visible;
        }
    }

    private void PlaySound(bool enabled, SoundId sound)
    {
        if (enabled) AudioServices.Sfx.PlayAt(sound, transform.position);
    }

    private void SetTrigger(string trigger)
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

    private void Log(string message)
    {
        if (debugLogs) Debug.Log("[Sombra] " + message, this);
    }
}
