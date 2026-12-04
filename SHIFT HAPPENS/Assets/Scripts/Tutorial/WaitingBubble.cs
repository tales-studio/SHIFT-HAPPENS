using ShiftHappens.Sequences;
using UnityEngine;

[DisallowMultipleComponent]
public class WaitingBubble : MonoBehaviour
{
    [SerializeField] private Sequence sequence;
    [SerializeField] private GameObject bubble;
    [SerializeField, Min(0f)] private float fadeDuration = 0.25f;
    [SerializeField, Range(0f, 1f)] private float popStartScale = 0.6f;
    [SerializeField, Min(0f)] private float floatHeight = 0.12f;
    [SerializeField, Min(0f)] private float floatSpeed = 2f;

    private SpriteRenderer[] renderers = new SpriteRenderer[0];
    private float[] baseAlphas = new float[0];
    private Transform bubbleTransform;
    private Vector3 basePosition;
    private Vector3 baseScale = Vector3.one;
    private float alpha;
    private float target;
    private float floatTime;
    private bool reappear;

    private float FadeStep => fadeDuration > 0f ? Time.deltaTime / fadeDuration : 1f;
    private float PopScale => Mathf.LerpUnclamped(popStartScale, 1f, EaseOutBack(alpha));
    private float FloatOffset => Mathf.Sin(floatTime * floatSpeed) * floatHeight;

    private void Awake()
    {
        if (bubble == null) return;

        bubbleTransform = bubble.transform;
        basePosition = bubbleTransform.localPosition;
        baseScale = bubbleTransform.localScale;

        renderers = bubble.GetComponentsInChildren<SpriteRenderer>(true);
        baseAlphas = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            baseAlphas[i] = renderers[i].color.a;
        }
    }

    private void OnEnable()
    {
        if (sequence != null)
        {
            sequence.StepStarted += HandleStepStarted;
            sequence.Ended += HandleEnded;
        }

        HideInstantly();
        Show(sequence != null && sequence.IsPlaying && IsWaiting(sequence.Current));
    }

    private void OnDisable()
    {
        if (sequence != null)
        {
            sequence.StepStarted -= HandleStepStarted;
            sequence.Ended -= HandleEnded;
        }

        HideInstantly();
    }

    private void Update()
    {
        if (bubble == null || !bubble.activeSelf) return;

        floatTime += Time.deltaTime;
        alpha = Mathf.MoveTowards(alpha, target, FadeStep);
        ApplyLook();

        if (alpha > 0f || target > 0f) return;

        if (reappear) Reappear();
        else bubble.SetActive(false);
    }

    private void HandleStepStarted(SequenceStep step)
    {
        bool waiting = IsWaiting(step);
        reappear = waiting && bubble != null && bubble.activeSelf;

        Show(waiting && !reappear);
    }

    private void Reappear()
    {
        reappear = false;
        floatTime = 0f;
        target = 1f;
    }

    private void HandleEnded()
    {
        reappear = false;
        Show(false);
    }

    private void Show(bool visible)
    {
        target = visible ? 1f : 0f;
        if (!visible || bubble == null || bubble.activeSelf) return;

        floatTime = 0f;
        bubble.SetActive(true);
    }

    private void HideInstantly()
    {
        reappear = false;
        target = 0f;
        alpha = 0f;
        floatTime = 0f;
        ApplyLook();
        if (bubble != null) bubble.SetActive(false);
    }

    private void ApplyLook()
    {
        if (bubbleTransform != null)
        {
            bubbleTransform.localPosition = basePosition + Vector3.up * FloatOffset;
            bubbleTransform.localScale = baseScale * PopScale;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Color color = renderers[i].color;
            color.a = baseAlphas[i] * alpha;
            renderers[i].color = color;
        }
    }

    private static float EaseOutBack(float t)
    {
        const float overshoot = 1.70158f;
        float shifted = t - 1f;
        return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
    }

    private static bool IsWaiting(SequenceStep step) => step is PromptedStep;
}
