using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Va en el objeto padre de las luces de emergencia ("Safe Zones").
// Apaga todas las Light2D hijas al empezar y las enciende cuando el juego
// entra en la fase Outbreak. Una vez encendidas se quedan así hasta el final.
// Con la luz apagada, su SafeZone no protege.
[DisallowMultipleComponent]
public class EmergencyLights : MonoBehaviour
{
    [Tooltip("Segundos que tardan en encenderse del todo.")]
    [SerializeField, Min(0f)] private float fadeDuration = 1.5f;

    private Light2D[] lights;
    private float[] intensities;
    private Coroutine fade;
    private GameManager game;
    private bool isOn;

    private void Awake()
    {
        lights = GetComponentsInChildren<Light2D>(true);
        intensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) intensities[i] = lights[i].intensity;
        SetLit(false);
    }

    private void Start()
    {
        game = GameManager.Instance;
        if (game == null) return;

        game.OnPhaseChanged += HandlePhaseChanged;
        HandlePhaseChanged(game.CurrentPhase);
    }

    private void OnDestroy()
    {
        if (game != null) game.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        bool on = phase == GamePhase.Outbreak || (isOn && phase == GamePhase.Ended);
        if (on == isOn) return;

        SetLit(on);
        if (on && fadeDuration > 0f) fade = StartCoroutine(FadeIn());
    }

    private void SetLit(bool on)
    {
        isOn = on;
        if (fade != null) StopCoroutine(fade);
        fade = null;
        SetIntensity(1f);

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null) lights[i].enabled = on;
        }
    }

    private IEnumerator FadeIn()
    {
        for (float time = 0f; time < fadeDuration; time += Time.deltaTime)
        {
            SetIntensity(Mathf.SmoothStep(0f, 1f, time / fadeDuration));
            yield return null;
        }
        SetIntensity(1f);
        fade = null;
    }

    private void SetIntensity(float factor)
    {
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null) lights[i].intensity = intensities[i] * factor;
        }
    }
}
