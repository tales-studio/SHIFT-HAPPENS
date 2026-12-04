using ShiftHappens.Sequences;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class TutorialBarrier : MonoBehaviour
{
    [SerializeField] private Sequence tutorial;

    private Collider2D barrier;

    private void Awake()
    {
        barrier = GetComponent<Collider2D>();
        barrier.enabled = false;

        if (barrier.isTrigger)
        {
            Debug.LogWarning($"{name}: the TutorialBarrier collider is a trigger, so it won't block the player.", this);
        }
    }

    private void OnEnable()
    {
        if (tutorial == null) return;

        tutorial.Started += HandleStarted;
        tutorial.Ended += HandleEnded;
        barrier.enabled = tutorial.IsPlaying;
    }

    private void OnDisable()
    {
        if (tutorial == null) return;

        tutorial.Started -= HandleStarted;
        tutorial.Ended -= HandleEnded;
    }

    private void HandleStarted()
    {
        barrier.enabled = true;
    }

    private void HandleEnded()
    {
        barrier.enabled = false;
    }
}
