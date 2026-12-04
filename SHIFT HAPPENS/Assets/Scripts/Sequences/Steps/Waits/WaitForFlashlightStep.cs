using ShiftHappens.Sequences;
using UnityEngine;

public class WaitForFlashlightStep : PromptedStep
{
    private FlashlightBattery battery;

    protected override void BeginWait()
    {
        if (Player.Instance != null && Player.Instance.Flashlight != null)
            battery = Player.Instance.Flashlight.GetComponent<FlashlightBattery>();

        if (battery == null) Complete();
    }

    protected override void EndWait()
    {
        battery = null;
    }

    private void Update()
    {
        if (!IsRunning || battery == null) return;

        if (battery.IsLit) Complete();
    }
}
