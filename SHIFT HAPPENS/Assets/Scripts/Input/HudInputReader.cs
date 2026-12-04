using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ShiftHappens.Input;

[DisallowMultipleComponent]
public class HudInputReader : MonoBehaviour, IHudInput
{
    [SerializeField] private InputActionReference pauseAction;
    [SerializeField] private InputActionReference backAction;
    [SerializeField] private InputActionReference phoneAction;
    [SerializeField] private InputActionReference scrollTasksAction;

    public event Action PausePressed;
    public event Action BackPressed;
    public event Action PhoneToggled;
    public event Action<float> TasksScrolled;

    private void Awake()
    {
        UIServices.Register(this);
    }

    private void OnDestroy()
    {
        UIServices.Unregister(this);
    }

    private void OnEnable()
    {
        pauseAction.AddPerformed(HandlePause);
        backAction.AddPerformed(HandleBack);
        phoneAction.AddPerformed(HandlePhone);
        scrollTasksAction.AddPerformed(HandleScrollTasks);
    }

    private void OnDisable()
    {
        pauseAction.RemovePerformed(HandlePause);
        backAction.RemovePerformed(HandleBack);
        phoneAction.RemovePerformed(HandlePhone);
        scrollTasksAction.RemovePerformed(HandleScrollTasks);
    }

    private void HandlePause(InputAction.CallbackContext context)
    {
        PausePressed?.Invoke();
    }

    private void HandleBack(InputAction.CallbackContext context)
    {
        BackPressed?.Invoke();
    }

    private void HandlePhone(InputAction.CallbackContext context)
    {
        PhoneToggled?.Invoke();
    }

    private void HandleScrollTasks(InputAction.CallbackContext context)
    {
        TasksScrolled?.Invoke(context.ReadValue<float>());
    }
}
