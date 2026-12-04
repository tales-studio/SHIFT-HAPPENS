using System.Collections;
using ShiftHappens.Dialogue;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public class BlackoutSequence : MonoBehaviour
{
    [Header("Lights")]
    [SerializeField] private Light2D[] lights;
    [SerializeField, Range(0f, 1f)] private float darkIntensity = 0.25f;
    [SerializeField] private Color hostileColor = new Color(0.7f, 0.75f, 1f);

    [Header("Lamps")]
    [SerializeField, Range(0f, 1f)] private float lampDarkIntensity = 0.5f;

    [Header("Global light")]
    [Tooltip("Global Light 2D de la escena. Tras el apagón toma estos valores exactos.")]
    [SerializeField] private Light2D globalLight;
    [SerializeField, Min(0f)] private float blackoutGlobalIntensity = 0.2f;

    [Header("After blackout")]
    [Tooltip("Objetos que se activan tras el apagón (p.ej. las luces locales de Ramón).")]
    [SerializeField] private GameObject[] enableAfterBlackout;

    [Header("Flicker")]
    [SerializeField, Min(0)] private int flickerCount = 4;
    [SerializeField, Min(0f)] private float flickerInterval = 0.12f;
    [SerializeField] private SoundId flickerSound = SoundId.LightFlicker;

    [Header("Darkness")]
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.3f;
    [SerializeField, Min(0f)] private float holdDuration = 2.5f;
    [SerializeField, Min(0f)] private float fadeInDuration = 3f;
    [SerializeField] private SoundId darknessSound = SoundId.NPCStudentsScream;

    [Header("Wake up")]
    [SerializeField] private Transform wakeUpPoint;
    [SerializeField] private DialogueData wakeUpDialogue;

    private GameManager gameManager;
    private PlayerMovement lockedMovement;
    private float[] originalIntensities;
    private Light2D[] lamps;
    private float[] lampIntensities;
    private Coroutine routine;
    private DialogueHandle wakeUpHandle;

    private void Start()
    {
        gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.OnBlackout += HandleBlackout;
    }

    private void OnDestroy()
    {
        if (gameManager != null) gameManager.OnBlackout -= HandleBlackout;
    }

    private void OnDisable()
    {
        if (routine == null) return;

        StopCoroutine(routine);
        routine = null;
        DialogueServices.Presenter.Hide(wakeUpHandle);
        wakeUpHandle = null;
        UnlockPlayer();
    }

    private void HandleBlackout()
    {
        if (routine != null) return;

        routine = StartCoroutine(Play());
    }

    private IEnumerator Play()
    {
        LockPlayer();
        SaveLights();

        yield return Flicker();
        SetLights(lights, originalIntensities, darkIntensity, hostileColor);
        SetLights(lamps, lampIntensities, lampDarkIntensity, hostileColor);
        ApplyBlackoutLighting();
        AudioServices.Sfx.Play(darknessSound);

        IScreenFader fader = SceneServices.Fader;

        yield return fader.FadeOut(fadeOutDuration);
        yield return new WaitForSeconds(holdDuration);

        if (wakeUpPoint != null && Player.Instance != null)
            Player.Instance.Teleporter.PlaceAt(wakeUpPoint.position);

        yield return fader.FadeIn(fadeInDuration);
        yield return PlayWakeUpDialogue();

        UnlockPlayer();
        routine = null;
        gameManager.StartOutbreak();
    }

    private IEnumerator PlayWakeUpDialogue()
    {
        if (wakeUpDialogue == null) yield break;

        wakeUpHandle = DialogueServices.Presenter.Play(wakeUpDialogue);
        yield return new WaitUntil(IsWakeUpDone);
        wakeUpHandle = null;
    }

    private bool IsWakeUpDone() => wakeUpHandle == null || wakeUpHandle.IsDone;

    private IEnumerator Flicker()
    {
        for (int i = 0; i < flickerCount; i++)
        {
            SetAllLights(0f);
            AudioServices.Sfx.Play(flickerSound);
            yield return new WaitForSeconds(flickerInterval * Random.Range(0.5f, 1.5f));

            SetAllLights(1f);
            yield return new WaitForSeconds(flickerInterval * Random.Range(0.5f, 1.5f));
        }
    }

    private void ApplyBlackoutLighting()
    {
        if (globalLight != null)
        {
            globalLight.intensity = blackoutGlobalIntensity;
        }

        foreach (GameObject target in enableAfterBlackout)
        {
            if (target != null) target.SetActive(true);
        }
    }

    private void SaveLights()
    {
        lamps = FindLampLights();
        originalIntensities = SaveIntensities(lights);
        lampIntensities = SaveIntensities(lamps);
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

    private static float[] SaveIntensities(Light2D[] targets)
    {
        float[] intensities = new float[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null) intensities[i] = targets[i].intensity;
        }
        return intensities;
    }

    private void SetAllLights(float intensityMultiplier)
    {
        SetLights(lights, originalIntensities, intensityMultiplier, null);
        SetLights(lamps, lampIntensities, intensityMultiplier, null);
    }

    private static void SetLights(Light2D[] targets, float[] intensities, float intensityMultiplier, Color? color)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            Light2D target = targets[i];
            if (target == null) continue;

            target.intensity = intensities[i] * intensityMultiplier;
            if (color.HasValue) target.color = color.Value;
        }
    }

    private void LockPlayer()
    {
        if (Player.Instance == null) return;

        lockedMovement = Player.Instance.Movement;
        lockedMovement.AddLock(this);
    }

    private void UnlockPlayer()
    {
        if (lockedMovement == null) return;

        lockedMovement.RemoveLock(this);
        lockedMovement = null;
    }
}
