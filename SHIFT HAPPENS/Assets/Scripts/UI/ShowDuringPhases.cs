using UnityEngine;

// Muestra este Canvas solo en las fases indicadas (por defecto Blackout y Outbreak).
// Apaga el componente Canvas en vez del GameObject, para que los scripts
// del objeto (BPMDisplay y su latido) sigan funcionando aunque no se vea.
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public class ShowDuringPhases : MonoBehaviour
{
    [SerializeField] private GamePhase[] visibleIn = { GamePhase.Blackout, GamePhase.Outbreak };

    private Canvas canvas;
    private GameManager game;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        canvas.enabled = false;
    }

    private void Start()
    {
        game = GameManager.Instance;
        if (game == null) return;

        game.OnPhaseChanged += HandlePhaseChanged;
        HandlePhaseChanged(game.CurrentPhase);
    }

    private void OnDestroy()
    {
        if (game != null) game.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        canvas.enabled = System.Array.IndexOf(visibleIn, phase) >= 0;
    }
}
