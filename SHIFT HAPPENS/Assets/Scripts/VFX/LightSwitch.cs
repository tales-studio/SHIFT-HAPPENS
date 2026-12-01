using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light2D))]
public class LightSwitch : MonoBehaviour
{
    private Light2D target;

    public bool IsOn => Target().enabled;

    public void SetOn(bool on)
    {
        Target().enabled = on;
    }

    private Light2D Target()
    {
        if (target == null) target = GetComponent<Light2D>();
        return target;
    }
}
