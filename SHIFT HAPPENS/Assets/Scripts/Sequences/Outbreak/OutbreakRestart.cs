using ShiftHappens.Sequences;
using UnityEngine;

// Reinicia la fase Outbreak cuando la Sombra atrapa a Ramón.
// Va en el mismo objeto que la Sequence del reinicio (como PlayOnBlackout).
[DisallowMultipleComponent]
[RequireComponent(typeof(Sequence))]
public class OutbreakRestart : MonoBehaviour
{
    private Sequence sequence;
    private GameManager game;
    private ShadowBrain shadow;
    private ISnapshot clockAtOutbreak; // hora a la que empezó el Outbreak
    private bool holding;

    private void Awake()
    {
        sequence = GetComponent<Sequence>();
        sequence.Ended += ReleaseHold;
    }

    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.OnPhaseChanged += HandlePhaseChanged;

        shadow = FindFirstObjectByType<ShadowBrain>();
        if (shadow != null) shadow.RestartRequested += HandleRestartRequested;
        else Debug.LogWarning("OutbreakRestart: no hay ShadowBrain en la escena.", this);
    }

    private void OnDestroy()
    {
        if (sequence != null) sequence.Ended -= ReleaseHold;
        if (game != null) game.OnPhaseChanged -= HandlePhaseChanged;
        if (shadow != null) shadow.RestartRequested -= HandleRestartRequested;
        ReleaseHold();
    }

    // Guarda la hora al empezar el Outbreak para volver a ella
    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Outbreak && game.Clock != null)
            clockAtOutbreak = game.Clock.Capture();
    }

    private void HandleRestartRequested()
    {
        if (sequence.IsPlaying) return;

        // Congela el turno mientras dura la secuencia
        if (game != null)
        {
            game.AddShiftHold(this);
            holding = true;
        }
        sequence.Play();
    }

    private void ReleaseHold()
    {
        if (!holding) return;
        holding = false;
        if (game != null) game.RemoveShiftHold(this);
    }

    // Lo llama RestartOutbreakStep con la pantalla en negro
    public void ResetWorld()
    {
        if (clockAtOutbreak != null) clockAtOutbreak.Restore();
        if (TaskManager.Instance != null) TaskManager.Instance.ClearTasks();
        if (AnxietyManager.Instance != null) AnxietyManager.Instance.ResetAnxiety();
        if (HallucinationController.Instance != null) HallucinationController.Instance.ClearAll();

        ShadowBehaviour shadowBehaviour = shadow != null ? shadow.GetComponent<ShadowBehaviour>() : null;
        if (shadowBehaviour != null) shadowBehaviour.ResetShadow();
    }
}
