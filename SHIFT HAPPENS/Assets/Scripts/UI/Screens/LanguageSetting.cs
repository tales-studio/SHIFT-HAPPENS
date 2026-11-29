using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LanguageSetting : MonoBehaviour, IMoveHandler
{
    [SerializeField] private TMP_Text valueLabel;
    [SerializeField] private LocalizedString languageName;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(Next);
        if (previousButton != null) previousButton.onClick.AddListener(Previous);
        if (nextButton != null) nextButton.onClick.AddListener(Next);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(Next);
        if (previousButton != null) previousButton.onClick.RemoveListener(Previous);
        if (nextButton != null) nextButton.onClick.RemoveListener(Next);
    }

    private void OnEnable()
    {
        Translations.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        Translations.Changed -= Refresh;
    }

    public void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left) Step(-1);
        else if (eventData.moveDir == MoveDirection.Right) Step(1);
    }

    private void Next() => Step(1);

    private void Previous() => Step(-1);

    private void Step(int direction)
    {
        if (!Translations.IsReady) return;

        List<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
        if (locales.Count < 2) return;

        int current = locales.IndexOf(LocalizationSettings.SelectedLocale);
        int next = (current + direction + locales.Count) % locales.Count;
        LocalizationSettings.SelectedLocale = locales[next];
    }

    private void Refresh()
    {
        if (valueLabel != null) valueLabel.text = Translations.Get(languageName);
    }
}
