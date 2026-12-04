using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light2D))]
public class SquizoLight : MonoBehaviour, IRealityView
{
    [SerializeField] private Color squizoColor = new Color(1f, 0.1f, 0.1f, 1f);
    [SerializeField] private LightFlicker flicker;

    private readonly HashSet<RealityRegion> squizoSources = new HashSet<RealityRegion>();

    private Light2D target;
    private Color colorBeforeSquizo;
    private bool isSquizo;

    public Vector2 Position => transform.position;

    private void Awake()
    {
        target = GetComponent<Light2D>();
        if (flicker == null) flicker = GetComponent<LightFlicker>();
    }

    private void OnEnable()
    {
        RealityViews.Register(this);
    }

    private void OnDisable()
    {
        RealityViews.Unregister(this);
        squizoSources.Clear();
        Apply();
    }

    public void SetLayer(RealityRegion source, RealityLayer layer)
    {
        if (layer == RealityLayer.Squizo) squizoSources.Add(source);
        else squizoSources.Remove(source);

        Apply();
    }

    private void Apply()
    {
        bool squizo = squizoSources.Count > 0;
        if (squizo == isSquizo || target == null) return;

        isSquizo = squizo;
        if (flicker != null) flicker.enabled = squizo;

        if (squizo)
        {
            colorBeforeSquizo = target.color;
            target.color = squizoColor;
        }
        else if (target.color == squizoColor)
        {
            target.color = colorBeforeSquizo;
        }
    }
}
