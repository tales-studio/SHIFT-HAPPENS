using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ShiftHappens.Input;

[DisallowMultipleComponent]
public class PlayerInputReader : MonoBehaviour, IPlayerInput
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference sneakAction;
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private InputActionReference aimAction;
    [SerializeField] private InputActionReference aimStickAction;
    [SerializeField] private InputActionReference reloadAction;

    public event Action Interacted;
    public event Action Reloaded;

    public Vector2 Move => moveAction.ReadValueOrDefault<Vector2>();
    public bool IsSneakHeld => sneakAction.IsHeld();
    public Vector2 AimScreenPosition => aimAction.ReadValueOrDefault<Vector2>();
    public Vector2 AimStick => aimStickAction.ReadValueOrDefault<Vector2>();
    public bool IsAimActive => aimAction.IsEnabled();
    public bool UsingGamepad => InputServices.Device.Current == InputDeviceKind.Gamepad;
    public string InteractPrompt => InputServices.Prompts.GetLabel(interactAction);

    private void OnEnable()
    {
        interactAction.AddPerformed(HandleInteract);
        reloadAction.AddPerformed(HandleReload);
    }

    private void OnDisable()
    {
        interactAction.RemovePerformed(HandleInteract);
        reloadAction.RemovePerformed(HandleReload);
    }

    private void HandleInteract(InputAction.CallbackContext context)
    {
        Interacted?.Invoke();
    }

    private void HandleReload(InputAction.CallbackContext context)
    {
        Reloaded?.Invoke();
    }
}
