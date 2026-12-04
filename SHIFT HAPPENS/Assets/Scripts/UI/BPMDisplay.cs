using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

public class BPMDisplay : MonoBehaviour
{
    private const string DefaultFormat = "{0} BPM";

    [SerializeField] private TMP_Text bpmText;
    [SerializeField] private LocalizedString bpmFormat;
    [SerializeField] private Transform heartIcon;

    [SerializeField] private float minBpm = 60f;
    [SerializeField] private float maxBpm = 180f;

    [SerializeField] private float smoothSpeed = 3f;

    [SerializeField] private float pulseSize = 0.25f;

    private float displayedBpm;
    private float beatPhase;
    private string format = DefaultFormat;
    private int shownBpm = -1;

    public event Action Beat;

    private void OnEnable()
    {
        Translations.Changed += CacheFormat;
        CacheFormat();
    }

    private void OnDisable()
    {
        Translations.Changed -= CacheFormat;
    }

    private void CacheFormat()
    {
        string text = Translations.Get(bpmFormat);
        format = string.IsNullOrEmpty(text) ? DefaultFormat : text;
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
        bpmText.text = string.Format(format, bpm);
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

        heartIcon.localScale = new Vector3(scale, scale, 1f);
    }
}
