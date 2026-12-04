using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference sneakAction;
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private InputActionReference aimAction;
    [SerializeField] private InputActionReference aimStickAction;
    [SerializeField] private InputActionReference reloadAction;

    private PlayerInput playerInput;

    public event Action Interacted;
    public event Action Reloaded;

    public Vector2 Move => moveAction.action.ReadValue<Vector2>();
    public bool IsSneakHeld => sneakAction.action.IsPressed();
    public Vector2 AimScreenPosition => aimAction.action.ReadValue<Vector2>();
    public Vector2 AimStick => aimStickAction.action.ReadValue<Vector2>();
    public bool IsAimActive => aimAction.action.enabled;
    public InputAction InteractAction => interactAction.action;
    public InputAction ReloadAction => reloadAction.action;
    public bool UsingGamepad => HasGamepad();

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
    }

    private void Start()
    {
        if (InputContextService.Instance != null) InputContextService.Instance.Refresh();
    }

    private void OnEnable()
    {
        interactAction.action.performed += HandleInteract;
        reloadAction.action.performed += HandleReload;
    }

    private void OnDisable()
    {
        interactAction.action.performed -= HandleInteract;
        reloadAction.action.performed -= HandleReload;
    }

    private bool HasGamepad()
    {
        if (playerInput == null) return false;

        foreach (InputDevice device in playerInput.devices)
            if (device is Gamepad) return true;

        return false;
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
