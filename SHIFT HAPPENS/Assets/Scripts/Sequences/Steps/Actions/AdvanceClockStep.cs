using ShiftHappens.Sequences;
using UnityEngine;

public class AdvanceClockStep : SequenceStep
{
    [SerializeField, Min(0f)] private float minutes = 15f;
    [SerializeField] private WaitForTaskStep rewardFor;

    private TaskData RewardData => rewardFor != null && rewardFor.Task != null ? rewardFor.Task.Data : null;
    private float Minutes => RewardData != null ? RewardData.minutesGainedOnComplete : minutes;
    private bool AlreadyRewarded => rewardFor != null && rewardFor.WasCompleted;

    protected override void OnEnter()
    {
        Advance();
        Complete();
    }

    protected override void OnFastForward()
    {
        Advance();
    }

    private void Advance()
    {
        if (AlreadyRewarded) return;

        ShiftClock clock = GameManager.Instance != null ? GameManager.Instance.Clock : null;
        if (clock != null) clock.AdvanceTime(Minutes);
    }
}
