using System;
using UnityEngine.InputSystem;

namespace ShiftHappens.Input
{
    public interface IInputBindings
    {
        bool IsRebinding { get; }

        void Rebind(InputAction action, int bindingIndex, Action finished);
        void CancelRebind();
        void ResetAll();
    }
}
