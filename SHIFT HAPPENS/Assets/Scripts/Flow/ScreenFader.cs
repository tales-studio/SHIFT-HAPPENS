using System.Collections;
using UnityEngine;
using ShiftHappens.UI;

[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public class ScreenFader : MonoBehaviour, IScreenFader
{
    private static ScreenFader instance;

    [SerializeField] private CanvasGroup fadePanel;
    [SerializeField, Min(0f)] private float defaultDuration = 0.4f;

    private int fadeVersion;

    public bool IsFaded => fadePanel.alpha >= 1f;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        SetAlpha(0f);
        SceneServices.Register(this);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneServices.Unregister(this);
        instance = null;
    }

    public IEnumerator FadeOut(float duration = -1f) => FadeTo(1f, duration);

    public IEnumerator FadeIn(float duration = -1f) => FadeTo(0f, duration);

    public void ClearNow()
    {
        fadeVersion++;
        SetAlpha(0f);
    }

    private IEnumerator FadeTo(float target, float duration)
    {
        int version = ++fadeVersion;

        if (Mathf.Approximately(fadePanel.alpha, target))
        {
            SetAlpha(target);
            yield break;
        }

        float time = duration < 0f ? defaultDuration : duration;
        fadePanel.blocksRaycasts = true;

        yield return UITween.Fade(fadePanel, target, time, () => version != fadeVersion);

        if (version == fadeVersion) SetAlpha(target);
    }

    private void SetAlpha(float alpha)
    {
        fadePanel.alpha = alpha;
        fadePanel.blocksRaycasts = alpha > 0f;
        fadePanel.interactable = false;
    }
}
