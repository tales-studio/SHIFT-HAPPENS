using ShiftHappens.Sequences;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Sequence))]
public class PlayOnBlackout : MonoBehaviour
{
    private Sequence sequence;
    private GameManager game;

    private void Awake()
    {
        sequence = GetComponent<Sequence>();
    }

    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.OnBlackout += HandleBlackout;
    }

    private void OnDestroy()
    {
        if (game != null) game.OnBlackout -= HandleBlackout;
    }

    private void OnDisable()
    {
        sequence.Stop();
    }

    private void HandleBlackout()
    {
        sequence.Play();
    }
}
