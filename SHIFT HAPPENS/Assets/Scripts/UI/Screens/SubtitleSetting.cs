using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using ShiftHappens.Localization;

public class SubtitleSetting : CycleSetting
{
    private const int SizeCount = 3;

    [SerializeField] private Toggle enabledToggle;
    [SerializeField] private LocalizedString smallText;
    [SerializeField] private LocalizedString mediumText;
    [SerializeField] private LocalizedString largeText;

    protected override void Awake()
    {
        base.Awake();
        if (enabledToggle != null) enabledToggle.onValueChanged.AddListener(SubtitleSettings.SetEnabled);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (enabledToggle != null) enabledToggle.onValueChanged.RemoveListener(SubtitleSettings.SetEnabled);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        SubtitleSettings.Changed += HandleSettingsChanged;
        HandleSettingsChanged();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        SubtitleSettings.Changed -= HandleSettingsChanged;
    }

    protected override int OptionIndex => (int)SubtitleSettings.Size;

    protected override int OptionCount => SizeCount;

    protected override void Step(int direction)
    {
        if (!SubtitleSettings.Enabled) return;

        int next = ((int)SubtitleSettings.Size + direction + SizeCount) % SizeCount;
        SubtitleSettings.SetSize((SubtitleSize)next);
    }

    protected override string CurrentText() => Translations.Get(TextFor(SubtitleSettings.Size));

    private void HandleSettingsChanged()
    {
        bool enabled = SubtitleSettings.Enabled;
        if (enabledToggle != null) enabledToggle.SetIsOnWithoutNotify(enabled);
        SetInteractable(enabled);
        SkipSizeWhenDisabled(enabled);
        Refresh();
    }

    private void SkipSizeWhenDisabled(bool enabled)
    {
        if (enabledToggle == null) return;

        Selectable below = MainButton.navigation.selectOnDown;

        Navigation toggleNavigation = enabledToggle.navigation;
        toggleNavigation.selectOnDown = enabled ? MainButton : below;
        enabledToggle.navigation = toggleNavigation;

        if (below == null) return;

        Navigation belowNavigation = below.navigation;
        belowNavigation.selectOnUp = enabled ? (Selectable)MainButton : enabledToggle;
        below.navigation = belowNavigation;
    }

    private LocalizedString TextFor(SubtitleSize size)
    {
        switch (size)
        {
            case SubtitleSize.Small: return smallText;
            case SubtitleSize.Large: return largeText;
            default: return mediumText;
        }
    }
}
