using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public class BlackoutLights : MonoBehaviour
{
    [SerializeField] private Light2D[] lights = new Light2D[0];
    [SerializeField] private Light2D globalLight;

    private Light2D[] lamps;
    private float[] lightIntensities;
    private float[] lampIntensities;

    private bool IsSaved => lamps != null;

    public void SetBrightness(float multiplier)
    {
        Save();
        Scale(lights, lightIntensities, multiplier, null);
        Scale(lamps, lampIntensities, multiplier, null);
    }

    public void Darken(float lightMultiplier, float lampMultiplier, Color color, float globalIntensity)
    {
        Save();
        Scale(lights, lightIntensities, lightMultiplier, color);
        Scale(lamps, lampIntensities, lampMultiplier, color);
        if (globalLight != null) globalLight.intensity = globalIntensity;
    }

    private void Save()
    {
        if (IsSaved) return;

        lamps = FindLampLights();
        lightIntensities = IntensitiesOf(lights);
        lampIntensities = IntensitiesOf(lamps);
    }

    private static Light2D[] FindLampLights()
    {
        LightSwitch[] switches = FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Light2D[] found = new Light2D[switches.Length];
        for (int i = 0; i < switches.Length; i++)
        {
            found[i] = switches[i].GetComponent<Light2D>();
        }

        return found;
    }

    private static float[] IntensitiesOf(Light2D[] targets)
    {
        float[] intensities = new float[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null) intensities[i] = targets[i].intensity;
        }

        return intensities;
    }

    private static void Scale(Light2D[] targets, float[] intensities, float multiplier, Color? color)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            Light2D target = targets[i];
            if (target == null) continue;

            target.intensity = intensities[i] * multiplier;
            if (color.HasValue) target.color = color.Value;
        }
    }
}
