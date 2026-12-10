using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;

public class BPMDisplay : MonoBehaviour
{
    private const string FallbackSuffix = " BPM";

    [SerializeField] private TMP_Text bpmText;
    [SerializeField] private LocalizedString bpmFormat;
    [SerializeField] private Transform heartIcon;

    [SerializeField] private float minBpm = 60f;
    [SerializeField] private float maxBpm = 180f;

    [SerializeField] private float smoothSpeed = 3f;

    [SerializeField] private float pulseSize = 0.25f;

    private float displayedBpm;
    private float beatPhase;
    private int shownBpm = -1;
    private float lastHeartScale = -1f;

    public event Action Beat;

    private void OnEnable()
    {
        Translations.Changed += ForgetShownBpm;
        ForgetShownBpm();
    }

    private void OnDisable()
    {
        Translations.Changed -= ForgetShownBpm;
    }

    private void ForgetShownBpm()
    {
        shownBpm = -1;
    }

    private void Start()
    {
        displayedBpm = minBpm;
    }

    private void Update()
    {
        IAnxietySource anxiety = UIServices.Anxiety;
        if (anxiety == null) return;

        float targetBpm = Mathf.Lerp(minBpm, maxBpm, anxiety.NormalizedAnxiety);

        displayedBpm = Mathf.Lerp(displayedBpm, targetBpm, smoothSpeed * Time.deltaTime);

        ShowBpm(Mathf.RoundToInt(displayedBpm));
        HeartbeatAnim();
    }

    private void ShowBpm(int bpm)
    {
        if (bpm == shownBpm) return;

        shownBpm = bpm;
        bpmText.text = Translations.FormatOr(bpmFormat, bpm + FallbackSuffix, bpm);
    }

    private void HeartbeatAnim()
    {
        if (heartIcon == null) return;

        beatPhase += (displayedBpm / 60f) * Time.deltaTime;
        if (beatPhase >= 1f)
        {
            beatPhase %= 1f;
            Beat?.Invoke();
        }

        float pulse = 1f - Mathf.Clamp01(beatPhase * 3f);
        float scale = 1f + pulse * pulseSize;

        if (!Mathf.Approximately(scale, lastHeartScale))
        {
            lastHeartScale = scale;
            heartIcon.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
