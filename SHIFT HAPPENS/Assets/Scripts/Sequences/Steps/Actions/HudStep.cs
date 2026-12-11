using ShiftHappens.Sequences;
using UnityEngine;
using ShiftHappens.UI;

public class HudStep : SequenceStep
{
    [SerializeField] private HudChannel channel;
    [SerializeField] private bool visible = true;
    [SerializeField] private bool instant;

    protected override void OnEnter()
    {
        Apply(instant);
        Complete();
    }

    protected override void OnFastForward()
    {
        Apply(true);
    }

    private void Apply(bool now)
    {
        if (channel != null) channel.SetVisible(visible, now);
    }
}
