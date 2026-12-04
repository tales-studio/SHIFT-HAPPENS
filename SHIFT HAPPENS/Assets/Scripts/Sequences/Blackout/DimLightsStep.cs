using ShiftHappens.Sequences;
using UnityEngine;

public class DimLightsStep : SequenceStep
{
    [SerializeField, Range(0f, 1f)] private float lightIntensity = 0.25f;
    [SerializeField, Range(0f, 1f)] private float lampIntensity = 0.5f;
    [SerializeField] private Color color = new Color(0.7f, 0.75f, 1f);
    [SerializeField, Min(0f)] private float globalIntensity = 0.2f;

    private BlackoutLights lights;

    private void Awake()
    {
        lights = GetComponentInParent<BlackoutLights>();
        if (lights == null) Debug.LogWarning($"{name}: no BlackoutLights on a parent, nothing will dim.", this);
    }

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
        if (lights != null) lights.Darken(lightIntensity, lampIntensity, color, globalIntensity);
    }
}
