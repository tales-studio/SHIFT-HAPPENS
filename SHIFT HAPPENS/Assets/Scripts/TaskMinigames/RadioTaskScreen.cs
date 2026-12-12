using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Completes the radio task when its power button is pressed.
/// </summary>
[DisallowMultipleComponent]
public sealed class RadioTaskScreen : TaskMinigameBase
{
    [SerializeField] private Button powerButton;

    private bool completed;

    protected override void OnBegin()
    {
        if (powerButton == null)
            powerButton = GetComponentInChildren<Button>(true);

        if (powerButton == null)
        {
            Debug.LogError($"{name}: no PowerButton was assigned or found in this radio minigame.", this);
            return;
        }

        completed = false;
        powerButton.interactable = true;
        powerButton.onClick.AddListener(HandlePowerButtonClicked);
    }

    private void OnDestroy()
    {
        if (powerButton != null)
            powerButton.onClick.RemoveListener(HandlePowerButtonClicked);
    }

    private void HandlePowerButtonClicked()
    {
        if (completed)
            return;

        completed = true;
        powerButton.interactable = false;
        CompleteTask();
    }
}
