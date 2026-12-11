using UnityEngine;
using ShiftHappens.Input;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class ResetBindingsButton : UIButtonAction
{
    protected override void Execute()
    {
        InputServices.Bindings.ResetAll();
    }
}
