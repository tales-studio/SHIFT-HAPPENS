using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using ShiftHappens.Localization;
using ShiftHappens.Cutscenes;

[DisallowMultipleComponent]
public class SubtitleView : MonoBehaviour
{
    private const string UnlinkedWarning = "SubtitleView: cutscene '{0}' has no subtitle table entry. Run Shift Happens/Localization/Build Subtitle Table.";
    private const string MissingWarning = "SubtitleView: no subtitle file found for cutscene '{0}' in '{1}'.";
    private const string UnknownFormatWarning = "SubtitleView: the subtitle file for cutscene '{0}' is in a format no parser can read.";

    private static readonly IReadOnlyList<SubtitleCue> NoCues = new SubtitleCue[0];

    [SerializeField] private RectTransform box;
    [SerializeField] private LayoutGroup boxLayout;
    [SerializeField] private TMP_Text text;
    [SerializeField] private LayoutElement textLayout;
    [SerializeField, Range(0.1f, 1f)] private float maxWidthFraction = 0.7f;
    [SerializeField, Min(1f)] private float smallFontSize = 24f;
    [SerializeField, Min(1f), FormerlySerializedAs("fontSize")] private float mediumFontSize = 30f;
    [SerializeField, Min(1f)] private float largeFontSize = 40f;

    private ICutscenePlayer player;
    private IPlaybackClock clock;
    private IReadOnlyList<SubtitleCue> cues = NoCues;
    private Cutscene current;
    private int shownIndex = -1;
    private int cursor;
    private int loadRequest;
    private float fittedAreaWidth = -1f;

    private float AreaWidth => ((RectTransform)box.parent).rect.width;

    private float MaxTextWidth => AreaWidth * maxWidthFraction - boxLayout.padding.horizontal;

    private void Awake()
    {
        Show(-1);
    }

    private void Start()
    {
        player = CutsceneServices.Player;
        clock = player as IPlaybackClock;
        player.Started += HandleStarted;
        player.Finished += HandleFinished;
    }

    private void OnDestroy()
    {
        if (player == null) return;

        player.Started -= HandleStarted;
        player.Finished -= HandleFinished;
    }

    private void OnEnable()
    {
        Translations.Changed += HandleTranslationsChanged;
        SubtitleSettings.Changed += ApplySettings;
        ApplySettings();
    }

    private void OnDisable()
    {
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

    private void HandleFinished(Cutscene cutscene, CutsceneResult result)
    {
        current = null;
        ShowCues(NoCues);
    }

    private void HandleTranslationsChanged()
    {
        if (current != null) Load();
    }

    private void Load()
    {
        ShowCues(NoCues);

        LocalizedTextAsset subtitles = current.Subtitles;
        if (subtitles == null || subtitles.IsEmpty)
        {
            Debug.LogWarning(string.Format(UnlinkedWarning, current.Id), current);
            return;
        }

        int request = loadRequest;
        subtitles.LoadAssetAsync().Completed += handle => HandleLoaded(request, handle.Result);
    }

    private void HandleLoaded(int request, TextAsset file)
    {
        if (request != loadRequest || current == null) return;
        if (file == null) Debug.LogWarning(string.Format(MissingWarning, current.Id, LocalizationServices.Languages.Current), current);

        ISubtitleParser parser = file != null ? SubtitleParsers.For(file.text) : null;
        if (file != null && parser == null) Debug.LogWarning(string.Format(UnknownFormatWarning, current.Id), current);

        ShowCues(parser != null ? parser.Parse(file.text) : NoCues);
    }

    private void ShowCues(IReadOnlyList<SubtitleCue> loaded)
    {
        loadRequest++;
        cues = loaded;
        cursor = 0;
        Show(-1);
    }

    private int CueIndexAt(double time)
    {
        if (time < cues[cursor].Start) cursor = 0;
        while (cursor < cues.Count - 1 && time >= cues[cursor + 1].Start) cursor++;

        return cues[cursor].IsShownAt(time) ? cursor : -1;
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
