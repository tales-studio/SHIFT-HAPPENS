using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Three-click plunger minigame for the broken toilet task.
/// </summary>
[DisallowMultipleComponent]
public sealed class FixToiletTaskScreen : TaskMinigameBase
{
    [Header("Plunger")]
    [SerializeField] private Button plungerButton;
    [SerializeField] private Image plungerImage;
    [SerializeField] private Sprite plungerUpSprite;
    [SerializeField] private Sprite plungerDownSprite;
    [SerializeField, Min(1)] private int pressesRequired = 3;
    [SerializeField, Min(0.01f)] private float pressFeedbackDuration = 0.12f;
    [SerializeField, Min(0f)] private float clickCooldown = 0.5f;
    [SerializeField] private Color hoverTint = new Color(1f, 0.82f, 0.5f, 1f);

    [Header("Water")]
    [SerializeField] private Image waterImage;
    [SerializeField, Min(0f)] private float completionFeedbackDuration = 0.18f;

    private Vector3 initialWaterScale;
    private int pressCount;
    private bool completionStarted;
    private Coroutine plungerFeedback;
    private float nextAllowedClickTime;

    protected override void OnBegin()
    {
        if (!ValidateReferences())
            return;

        pressCount = 0;
        completionStarted = false;
        initialWaterScale = waterImage.rectTransform.localScale;
        waterImage.gameObject.SetActive(true);
        waterImage.rectTransform.localScale = initialWaterScale;
        plungerImage.sprite = plungerUpSprite;
        plungerButton.interactable = true;
        nextAllowedClickTime = Time.unscaledTime;
        ConfigureHoverHighlight();
        plungerButton.onClick.AddListener(HandlePlungerClick);
    }

    private void OnDestroy()
    {
        if (plungerButton != null)
            plungerButton.onClick.RemoveListener(HandlePlungerClick);
    }

    private bool ValidateReferences()
    {
        if (plungerButton != null && plungerImage != null && plungerUpSprite != null &&
            plungerDownSprite != null && waterImage != null && pressesRequired > 0)
            return true;

        Debug.LogError($"{name}: assign the plunger button, both plunger sprites, and water image.", this);
        return false;
    }

    private void HandlePlungerClick()
    {
        if (completionStarted || pressCount >= pressesRequired)
            return;

        if (Time.unscaledTime < nextAllowedClickTime)
            return;

        ClearButtonSelection();
        nextAllowedClickTime = Time.unscaledTime + clickCooldown;

        pressCount++;
        plungerImage.sprite = plungerDownSprite;

        if (plungerFeedback != null)
            StopCoroutine(plungerFeedback);
        plungerFeedback = StartCoroutine(ShowPlungerRelease());

        float remainingWater = 1f - (float)pressCount / pressesRequired;
        waterImage.rectTransform.localScale = initialWaterScale * remainingWater;

        if (pressCount < pressesRequired)
            return;

        completionStarted = true;
        plungerButton.interactable = false;
        StartCoroutine(CompleteAfterFeedback());
    }

    private void ConfigureHoverHighlight()
    {
        plungerButton.targetGraphic = plungerImage;
        plungerButton.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = plungerButton.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = hoverTint;
        colors.selectedColor = colors.normalColor;
        colors.pressedColor = hoverTint * 0.8f;
        colors.fadeDuration = 0.08f;
        plungerButton.colors = colors;
    }

    private void ClearButtonSelection()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentSelectedGameObject == plungerButton.gameObject)
            eventSystem.SetSelectedGameObject(null);
    }

    private IEnumerator ShowPlungerRelease()
    {
        yield return new WaitForSecondsRealtime(pressFeedbackDuration);

        if (plungerImage != null && !completionStarted)
            plungerImage.sprite = plungerUpSprite;

        plungerFeedback = null;
    }

    private IEnumerator CompleteAfterFeedback()
    {
        yield return new WaitForSecondsRealtime(completionFeedbackDuration);
        CompleteTask();
    }
}
