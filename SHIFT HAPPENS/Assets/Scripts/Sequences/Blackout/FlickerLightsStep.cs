using System.Collections;
using ShiftHappens.Sequences;
using UnityEngine;

public class FlickerLightsStep : SequenceStep
{
    [SerializeField, Min(0)] private int count = 4;
    [SerializeField, Min(0f)] private float interval = 0.12f;
    [SerializeField] private SoundId sound = SoundId.LightFlicker;

    private BlackoutLights lights;
    private Coroutine routine;

    private void Awake()
    {
        lights = GetComponentInParent<BlackoutLights>();
        if (lights == null) Debug.LogWarning($"{name}: no BlackoutLights on a parent, nothing will flicker.", this);
    }

    protected override void OnEnter()
    {
        if (lights == null)
        {
            Complete();
            return;
        }

        routine = StartCoroutine(Flicker());
    }

    protected override void OnExit()
    {
        if (routine == null) return;

        StopCoroutine(routine);
        routine = null;
        lights.SetBrightness(1f);
    }

    private IEnumerator Flicker()
    {
        for (int i = 0; i < count; i++)
        {
            lights.SetBrightness(0f);
            AudioServices.Sfx.Play(sound);
            yield return RandomPause();

            lights.SetBrightness(1f);
            yield return RandomPause();
        }

        routine = null;
        Complete();
    }

    private WaitForSeconds RandomPause() => new WaitForSeconds(interval * Random.Range(0.5f, 1.5f));
}
