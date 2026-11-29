using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Serialization;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SubtitleView : MonoBehaviour
{
    private static readonly IReadOnlyList<SubtitleCue> NoCues = new SubtitleCue[0];

    [SerializeField] private MonoBehaviour playerBehaviour;
    [SerializeField] private RectTransform container;
    [SerializeField] private TextRole role = TextRole.Body;
    [SerializeField, Min(1f)] private float smallFontSize = 24f;
    [SerializeField, Min(1f), FormerlySerializedAs("fontSize")] private float mediumFontSize = 30f;
    [SerializeField, Min(1f)] private float largeFontSize = 40f;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color backgroundColor = new Color(0.07f, 0.07f, 0.09f, 0.85f);
    [SerializeField] private Vector2 padding = new Vector2(28f, 12f);
    [SerializeField, Min(0f)] private float bottomMargin = 90f;

    private readonly ISubtitleParser parser = new SrtParser();
    private ICutscenePlayer player;
    private IPlaybackClock clock;
    private IReadOnlyList<SubtitleCue> cues = NoCues;
    private Cutscene current;
    private int shownIndex = -1;
    private GameObject box;
    private TMP_Text text;

    private void Awake()
    {
        player = playerBehaviour as ICutscenePlayer;
        clock = playerBehaviour as IPlaybackClock;
        CreateBox();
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
        if (visible) text.text = cues[index].Text;
        box.SetActive(visible);
    }

    private void CreateBox()
    {
        box = new GameObject("Subtitles", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        box.layer = container.gameObject.layer;

        RectTransform boxRect = (RectTransform)box.transform;
        boxRect.SetParent(container, false);
        boxRect.SetAsLastSibling();
        boxRect.anchorMin = new Vector2(0.5f, 0f);
        boxRect.anchorMax = new Vector2(0.5f, 0f);
        boxRect.pivot = new Vector2(0.5f, 0f);
        boxRect.anchoredPosition = new Vector2(0f, bottomMargin);

        Image background = box.GetComponent<Image>();
        background.color = backgroundColor;
        background.raycastTarget = false;

        HorizontalLayoutGroup layout = box.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(Mathf.RoundToInt(padding.x), Mathf.RoundToInt(padding.x), Mathf.RoundToInt(padding.y), Mathf.RoundToInt(padding.y));
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = box.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject label = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        label.layer = box.layer;
        label.transform.SetParent(boxRect, false);
        label.AddComponent<TextStyle>().SetRole(role);

        text = label.GetComponent<TextMeshProUGUI>();
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }
}
