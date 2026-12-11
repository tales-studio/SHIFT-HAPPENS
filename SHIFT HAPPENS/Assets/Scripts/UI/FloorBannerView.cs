using System.Collections;
using TMPro;
using UnityEngine;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using ShiftHappens.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public class FloorBannerView : MonoBehaviour, ITransitionCard
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.2f;
    [SerializeField, Min(0f)] private float holdDuration = 0.5f;
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.4f;

    private CanvasGroup group;
    private Coroutine playRoutine;
    private TweenHandle fadeTween;
    private bool readyToReveal;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        SetAlpha(0f);
    }

    private void OnEnable()
    {
        SceneServices.Register(this);
    }

    private void OnDisable()
    {
        SceneServices.Unregister(this);
        fadeTween.Cancel();
        playRoutine = null;
        SetAlpha(0f);
    }

    public IEnumerator Play(Vector2 from, Vector2 to)
    {
        if (!isActiveAndEnabled) yield break;

        if (!LocationServices.IsAvailable) yield break;

        FloorId origin = LocationServices.Map.FloorNear(from);
        FloorId destination = LocationServices.Map.FloorNear(to);

        if (!origin.IsValid || !destination.IsValid || origin == destination) yield break;

        if (playRoutine != null) StopCoroutine(playRoutine);
        readyToReveal = false;
        playRoutine = StartCoroutine(PlayRoutine(destination));

        while (!readyToReveal && playRoutine != null)
        {
            yield return null;
        }
    }

    private IEnumerator PlayRoutine(FloorId floor)
    {
        if (titleText != null)
        {
            titleText.text = SpaceNames.Floor(floor);
        }

        fadeTween.Cancel();
        fadeTween = UITween.Fade(group, 1f, fadeInDuration);
        while (fadeTween.IsActive) yield return null;

        yield return new WaitForSecondsRealtime(holdDuration);

        readyToReveal = true;
        fadeTween = UITween.Fade(group, 0f, fadeOutDuration);
        while (fadeTween.IsActive) yield return null;
        playRoutine = null;
    }

    private void SetAlpha(float alpha)
    {
        group.alpha = alpha;
        group.interactable = false;
        group.blocksRaycasts = false;
    }
}
