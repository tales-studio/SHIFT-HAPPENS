using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public class BlackoutLights : MonoBehaviour
{
    [SerializeField] private Light2D[] lights = new Light2D[0];
    [SerializeField] private Light2D globalLight;
    [Tooltip("Intensidad de las lámparas al arreglar la luz, respecto a la original.")]
    [SerializeField, Range(0f, 1f)] private float restoredLampIntensity = 0.75f;

    private Light2D[] lamps;
    private float[] lightIntensities;
    private float[] lampIntensities;
    private Color[] lightColors;
    private Color[] lampColors;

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

    public void Restore()
    {
        if (!IsSaved) return;

        RestoreAll(lights, lightIntensities, lightColors);
        RestoreAll(lamps, lampIntensities, lampColors);
        Scale(lamps, lampIntensities, restoredLampIntensity, null);
    }

    private void Save()
    {
        if (IsSaved) return;

        lamps = FindLampLights();
        lightIntensities = IntensitiesOf(lights);
        lampIntensities = IntensitiesOf(lamps);
        lightColors = ColorsOf(lights);
        lampColors = ColorsOf(lamps);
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

    private static Color[] ColorsOf(Light2D[] targets)
    {
        Color[] colors = new Color[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null) colors[i] = targets[i].color;
        }

        return colors;
    }

    // La luz global no se restaura: tras el apagón el edificio se queda a oscuras.
    private void RestoreAll(Light2D[] targets, float[] intensities, Color[] colors)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null && targets[i] != globalLight)
            {
                targets[i].intensity = intensities[i];
                targets[i].color = colors[i];
            }
        }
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
