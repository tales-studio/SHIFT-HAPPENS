using ShiftHappens.Sequences;
using UnityEngine;

public class SetPhoneOpenStep : SequenceStep
{
    [SerializeField] private bool open;

    protected override void OnEnter()
    {
        Apply();
        Complete();
    }

    protected override void OnFastForward()
    {
        Apply();
    }

    private void Apply()
    {
        PhoneView phone = FindFirstObjectByType<PhoneView>();
        if (phone != null) phone.SetOpenInstantly(open);
    }
}
