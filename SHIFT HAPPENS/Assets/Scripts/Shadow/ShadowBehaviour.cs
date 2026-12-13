using BehaviourAPI.Core;
using BehaviourAPI.Core.Actions;
using BehaviourAPI.Core.Perceptions;
using BehaviourAPI.StateMachines;
using BehaviourAPI.UnityToolkit.GUIDesigner.Runtime;
using UnityEngine;

// Monta y ejecuta la FSM jerárquica de la Sombra con la BehaviourAPI.
//
// FSM de niveles: Inactiva, Nivel 1, Nivel 2, Nivel 3, Ausente y Asustando.
// Cada nivel ejecuta su propia sub-FSM mediante SubsystemAction.
//
// Lógica en ShadowBrain; aquí solo se conecta.
[RequireComponent(typeof(ShadowBrain))]
public class ShadowBehaviour : MonoBehaviour
{
    [Tooltip("Opcional: para ver las FSM en el editor en modo Debug.")]
    [SerializeField] private BSRuntimeDebugger runtimeDebugger;

    private ShadowBrain brain;
    private FSM levelsFsm;

    private void Awake()
    {
        brain = GetComponent<ShadowBrain>();
    }

    private void Start()
    {
        FSM level1 = BuildLevel1();
        FSM level2 = BuildLevel2();
        FSM level3 = BuildLevel3();
        levelsFsm = BuildLevelsFsm(level1, level2, level3);

        if (runtimeDebugger != null)
        {
            runtimeDebugger.RegisterGraph(levelsFsm, "Sombra - Niveles");
            runtimeDebugger.RegisterGraph(level1, "Sombra - Nivel 1");
            runtimeDebugger.RegisterGraph(level2, "Sombra - Nivel 2");
            runtimeDebugger.RegisterGraph(level3, "Sombra - Nivel 3");
        }

        levelsFsm.Start();
    }

    private void Update()
    {
        if (levelsFsm == null) return;

        // Congelada en pausa, secuencias (shift hold) y fuera del turno
        GameManager game = GameManager.Instance;
        bool held = game != null && !game.IsShiftRunning;
        brain.SetFrozen(held);
        if (held) return;

        levelsFsm.Update();
        brain.RetryAppear();
    }

    private void OnDestroy()
    {
        if (levelsFsm != null && levelsFsm.Status != Status.None) levelsFsm.Stop();
    }

    // Reinicio del Outbreak: vuelve a empezar desde Inactiva
    public void ResetShadow()
    {
        brain.ResetForRestart();
        if (levelsFsm == null) return;

        if (levelsFsm.Status != Status.None) levelsFsm.Stop();
        levelsFsm.Start();
    }

    // ==================================================================
    // FSM DE NIVELES (capa superior)
    // ==================================================================
    private FSM BuildLevelsFsm(FSM level1Fsm, FSM level2Fsm, FSM level3Fsm)
    {
        FSM fsm = new FSM();

        State inactive = fsm.CreateState("Inactiva",
            new FunctionalAction(brain.StartInactive, brain.UpdateInactive, null));

        // Cada nivel ejecuta una FSM completa (jerarquía)
        State level1 = fsm.CreateState("Nivel 1 - Calma", new SubsystemAction(level1Fsm));
        State level2 = fsm.CreateState("Nivel 2 - Rastreo", new SubsystemAction(level2Fsm));
        State level3 = fsm.CreateState("Nivel 3 - Caza", new SubsystemAction(level3Fsm));

        State absent = fsm.CreateState("Ausente",
            new FunctionalAction(brain.StartAbsent, brain.UpdateAbsent, null));

        State scare = fsm.CreateState("Asustando",
            new FunctionalAction(brain.StartScare, brain.UpdateScare, null));

        // Las transiciones de un estado se comprueban en el orden en que se crean:
        // primero la captura, luego la zona segura y por último los cambios de nivel.

        // Inactiva → Nivel 1
        fsm.CreateTransition("Empieza el Outbreak", inactive, level1,
            new ConditionPerception(brain.CanActivate));

        // Jugador alcanzado (el nivel 1 no ataca)
        fsm.CreateTransition("Alcanzado (N2)", level2, scare, new ConditionPerception(brain.HasCaughtPlayer));
        fsm.CreateTransition("Alcanzado (N3)", level3, scare, new ConditionPerception(brain.HasCaughtPlayer));

        // Zona segura o cambio de planta, desde cualquier nivel
        fsm.CreateTransition("Ausente (N1)", level1, absent, new ConditionPerception(brain.ShouldBeAbsent));
        fsm.CreateTransition("Ausente (N2)", level2, absent, new ConditionPerception(brain.ShouldBeAbsent));
        fsm.CreateTransition("Ausente (N3)", level3, absent, new ConditionPerception(brain.ShouldBeAbsent));

        // Subir de nivel: BPM >= umbral
        fsm.CreateTransition("BPM >= L2", level1, level2, new ConditionPerception(() => brain.ShouldRaiseTo(2)));
        fsm.CreateTransition("BPM >= L3", level2, level3, new ConditionPerception(() => brain.ShouldRaiseTo(3)));

        // Bajar de nivel: BPM < umbral - margen y sin persecución
        fsm.CreateTransition("BPM < L2 - m", level2, level1, new ConditionPerception(() => brain.ShouldLowerFrom(2)));
        fsm.CreateTransition("BPM < L3 - m", level3, level2, new ConditionPerception(() => brain.ShouldLowerFrom(3)));

        // Volver de Ausente al nivel que marque el BPM
        fsm.CreateTransition("Sale (N1)", absent, level1, new ConditionPerception(() => brain.CanReappearAt(1)));
        fsm.CreateTransition("Sale (N2)", absent, level2, new ConditionPerception(() => brain.CanReappearAt(2)));
        fsm.CreateTransition("Sale (N3)", absent, level3, new ConditionPerception(() => brain.CanReappearAt(3)));

        // Fin del susto → Inactiva (el reinicio lo hace OutbreakRestart)
        fsm.CreateTransition("Fin del susto", scare, inactive, statusFlags: StatusFlags.Finished);

        fsm.SetEntryState(inactive);
        return fsm;
    }

    // ==================================================================
    // NIVEL 1 · CALMA: Deambular ⇄ Observar (no persigue ni ataca)
    // ==================================================================
    private FSM BuildLevel1()
    {
        const int L = 1;
        FSM fsm = new FSM();

        State wander = fsm.CreateState("Deambular",
            new FunctionalAction(() => brain.StartWander(L), () => brain.UpdateWander(L), brain.StopMoving));

        State observe = fsm.CreateState("Observar",
            new FunctionalAction(() => brain.StartObserve(L), brain.UpdateObserve, brain.StopMoving));

        fsm.CreateTransition("Ve a Ramón", wander, observe, new ConditionPerception(() => brain.SeesPlayer(L)));
        fsm.CreateTransition("Pierde a Ramón", observe, wander, new ConditionPerception(() => brain.LostPlayer(L)));

        fsm.SetEntryState(wander);
        return fsm;
    }

    // ==================================================================
    // NIVEL 2 · RASTREO: Buscar en planta → Perseguir → Investigar
    // ==================================================================
    private FSM BuildLevel2()
    {
        const int L = 2;
        FSM fsm = new FSM();

        State search = fsm.CreateState("Buscar en planta",
            new FunctionalAction(() => brain.StartSearchVague(L), () => brain.UpdateSearchVague(L), brain.StopMoving));

        State chase = fsm.CreateState("Perseguir",
            new FunctionalAction(() => brain.StartChase(L), brain.UpdateChase, brain.StopChase));

        State investigate = fsm.CreateState("Investigar",
            new FunctionalAction(() => brain.StartInvestigate(L), brain.UpdateInvestigate, brain.StopMoving));

        fsm.CreateTransition("Ve a Ramón", search, chase, new ConditionPerception(() => brain.SeesPlayer(L)));

        // Lo pierde por distancia o porque se ha escondido (en este nivel la taquilla es segura)
        fsm.CreateTransition("Pierde a Ramón", chase, investigate, new ConditionPerception(() => brain.LostPlayer(L)));

        fsm.CreateTransition("Lo vuelve a ver", investigate, chase, new ConditionPerception(() => brain.SeesPlayer(L)));
        fsm.CreateTransition("No hay nadie", investigate, search, statusFlags: StatusFlags.Finished);

        fsm.SetEntryState(search);
        return fsm;
    }

    // ==================================================================
    // NIVEL 3 · CAZA: Rastrear → Perseguir → Rondar taquilla
    // ==================================================================
    private FSM BuildLevel3()
    {
        const int L = 3;
        FSM fsm = new FSM();

        State track = fsm.CreateState("Rastrear",
            new FunctionalAction(() => brain.StartSearchActively(L), () => brain.UpdateSearchActively(L), brain.StopMoving));

        State chase = fsm.CreateState("Perseguir",
            new FunctionalAction(() => brain.StartChase(L), brain.UpdateChase, brain.StopChase));

        State prowl = fsm.CreateState("Rondar taquilla",
            new FunctionalAction(() => brain.StartProwl(L), brain.UpdateProwl, brain.StopMoving));

        fsm.CreateTransition("Ve a Ramón", track, chase, new ConditionPerception(() => brain.SeesPlayer(L)));

        // Sabe que se ha escondido: ronda en vez de perderle (se comprueba antes que "Pierde")
        fsm.CreateTransition("Se esconde", chase, prowl, new ConditionPerception(brain.PlayerHidden));
        fsm.CreateTransition("Se esconde (rastreando)", track, prowl, new ConditionPerception(brain.PlayerHidden));

        fsm.CreateTransition("Pierde a Ramón", chase, track, new ConditionPerception(() => brain.LostPlayer(L)));

        fsm.CreateTransition("Sale y lo ve", prowl, chase, new ConditionPerception(() => brain.SeesPlayer(L)));
        fsm.CreateTransition("Se cansa de rondar", prowl, track, statusFlags: StatusFlags.Finished);

        fsm.SetEntryState(track);
        return fsm;
    }
}
