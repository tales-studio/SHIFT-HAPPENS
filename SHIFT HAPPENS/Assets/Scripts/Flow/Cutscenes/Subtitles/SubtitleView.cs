using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Serialization;
using UnityEngine.UI;
using ShiftHappens.Localization;

[DisallowMultipleComponent]
public class SubtitleView : MonoBehaviour
{
    private static readonly IReadOnlyList<SubtitleCue> NoCues = new SubtitleCue[0];

    [SerializeField] private MonoBehaviour playerBehaviour;
    [SerializeField] private RectTransform box;
    [SerializeField] private LayoutGroup boxLayout;
    [SerializeField] private TMP_Text text;
    [SerializeField] private LayoutElement textLayout;
    [SerializeField, Range(0.1f, 1f)] private float maxWidthFraction = 0.7f;
    [SerializeField, Min(1f)] private float smallFontSize = 24f;
    [SerializeField, Min(1f), FormerlySerializedAs("fontSize")] private float mediumFontSize = 30f;
    [SerializeField, Min(1f)] private float largeFontSize = 40f;

    private readonly ISubtitleParser parser = new SrtParser();
    private ICutscenePlayer player;
    private IPlaybackClock clock;
    private IReadOnlyList<SubtitleCue> cues = NoCues;
    private Cutscene current;
    private int shownIndex = -1;
    private float fittedAreaWidth = -1f;

    private float AreaWidth => ((RectTransform)box.parent).rect.width;

    private float MaxTextWidth => AreaWidth * maxWidthFraction - boxLayout.padding.horizontal;

    private void Awake()
    {
        player = playerBehaviour as ICutscenePlayer;
        clock = playerBehaviour as IPlaybackClock;
        Show(-1);
    }

    private void OnEnable()
    {
        if (player != null)
        {
            player.Started += HandleStarted;
            player.Finished += HandleFinished;
        }
        Translations.Changed += HandleTranslationsChanged;
        SubtitleSettings.Changed += ApplySettings;
        ApplySettings();
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.Started -= HandleStarted;
            player.Finished -= HandleFinished;
        }
        Translations.Changed -= HandleTranslationsChanged;
        SubtitleSettings.Changed -= ApplySettings;
    }

    private void ApplySettings()
    {
        text.fontSize = FontSizeFor(SubtitleSettings.Size);
        Show(shownIndex);
    }

    private float FontSizeFor(SubtitleSize size)
    {
        switch (size)
        {
            case SubtitleSize.Small: return smallFontSize;
            case SubtitleSize.Large: return largeFontSize;
            default: return mediumFontSize;
        }
    }

    private void Update()
    {
        if (current == null || clock == null || cues.Count == 0) return;

        int index = CueIndexAt(clock.PlaybackTime);
        if (index != shownIndex) Show(index);
        else if (box.gameObject.activeSelf && !Mathf.Approximately(AreaWidth, fittedAreaWidth)) FitWidth();
    }

    private void HandleStarted(Cutscene cutscene)
    {
        current = cutscene;
        Load();
    }

    private void HandleFinished(Cutscene cutscene)
    {
        current = null;
        cues = NoCues;
        Show(-1);
    }

    private void HandleTranslationsChanged()
    {
        if (current != null) Load();
    }

    private void Load()
    {
        TextAsset file = current.SubtitlesFor(LocaleCode());
        cues = file != null ? parser.Parse(file.text) : NoCues;
        Show(-1);
    }

    private static string LocaleCode()
    {
        if (!Translations.IsReady || LocalizationSettings.SelectedLocale == null) return string.Empty;
        return LocalizationSettings.SelectedLocale.Identifier.Code;
    }

    private int CueIndexAt(double time)
    {
        for (int i = 0; i < cues.Count; i++)
        {
            if (cues[i].IsShownAt(time)) return i;
        }
        return -1;
    }

    private void Show(int index)
    {
        shownIndex = index;
        bool visible = SubtitleSettings.Enabled && index >= 0 && index < cues.Count;
        if (visible)
        {
            text.text = cues[index].Text;
            FitWidth();
        }
        box.gameObject.SetActive(visible);
    }

    private void FitWidth()
    {
        fittedAreaWidth = AreaWidth;
        float naturalWidth = text.GetPreferredValues(text.text).x;
        textLayout.preferredWidth = MaxTextWidth > 0f ? Mathf.Min(naturalWidth, MaxTextWidth) : naturalWidth;
    }
}
