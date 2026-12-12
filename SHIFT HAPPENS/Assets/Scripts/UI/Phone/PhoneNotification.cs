using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class PhoneNotification : MonoBehaviour
{
    [SerializeField] private PhoneView phone;
    [SerializeField] private RectTransform banner;
    [SerializeField] private TMP_Text message;
    [SerializeField] private LocalizedString messageText;
    [SerializeField] private TMP_Text appName;
    [SerializeField] private LocalizedString appNameText;

    [Header("Motion")]
    [SerializeField] private Vector2 hiddenPosition = new Vector2(0f, 80f);
    [SerializeField] private Vector2 shownPosition = new Vector2(0f, -44f);
    [SerializeField, Min(0f)] private float slideInDuration = 0.4f;
    [SerializeField, Min(0f)] private float holdDuration = 2.2f;
    [SerializeField, Min(0f)] private float slideOutDuration = 0.25f;

    private ITaskEvents tasks;
    private TweenHandle slide;
    private Coroutine routine;
    private float holdLeft;
    private bool showAgain;

    private void Awake()
    {
        HideInstantly();
    }

    private void Start()
    {
        tasks = UIServices.Tasks;
        if (tasks != null) tasks.OnTaskActivated += HandleTaskActivated;
        if (phone != null) phone.OnOpenChanged += HandleOpenChanged;
    }

    private void OnDisable()
    {
        StopShowing();
    }

    private void OnDestroy()
    {
        if (tasks != null) tasks.OnTaskActivated -= HandleTaskActivated;
        if (phone != null) phone.OnOpenChanged -= HandleOpenChanged;
    }

    private void HandleTaskActivated(TaskLogic task)
    {
        if (phone == null || !phone.IsOpen || !isActiveAndEnabled) return;

        if (routine == null)
        {
            routine = StartCoroutine(Show());
            return;
        }

        if (holdLeft > 0f) holdLeft = holdDuration;
        else showAgain = true;
    }

    private void HandleOpenChanged(bool open)
    {
        if (!open) StopShowing();
    }

    private IEnumerator Show()
    {
        do
        {
            showAgain = false;
            message.text = Translations.Get(messageText);
            if (appName != null) appName.text = Translations.Get(appNameText);
            banner.anchoredPosition = hiddenPosition;
            banner.gameObject.SetActive(true);

            holdLeft = holdDuration;
            slide = UITween.Move(banner, shownPosition, slideInDuration, UIEase.OutBack);
            yield return UITween.Wait(slide);

            while (holdLeft > 0f)
            {
                holdLeft -= Time.unscaledDeltaTime;
                yield return null;
            }

            slide = UITween.Move(banner, hiddenPosition, slideOutDuration, UIEase.InQuad);
            yield return UITween.Wait(slide);
            banner.gameObject.SetActive(false);
        }
        while (showAgain);

        routine = null;
    }

    private void StopShowing()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        showAgain = false;
        holdLeft = 0f;
        HideInstantly();
    }

    private void HideInstantly()
    {
        slide.Cancel();
        if (banner == null) return;

        banner.anchoredPosition = hiddenPosition;
        banner.gameObject.SetActive(false);
    }
}
