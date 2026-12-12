using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ShiftHappens.UI;

public class VolumeSetting : MonoBehaviour
{
    [SerializeField] private AudioChannel channel = AudioChannel.Master;
    [SerializeField] private Slider slider;
    [SerializeField] private Toggle toggle;
    [SerializeField] private TMP_Text valueLabel;
    [SerializeField] private string valueFormat = "{0}%";
    [SerializeField, Range(0f, 1f)] private float dragStep = 0.1f;
    [SerializeField, Range(0.05f, 1f)] private float unmuteVolume = 0.5f;
    [SerializeField, Min(0f)] private float glideDuration = 0.3f;

    private IAudioVolumeService service;
    private SliderDragRelay dragRelay;
    private float lastPushed;
    private float lastAudible = -1f;
    private int shownPercent = -1;
    private bool gliding;
    private float glideFrom;
    private float glideTo;
    private float glideProgress;

    private bool IsDragging => dragRelay != null && dragRelay.IsHeld;

    private void Awake()
    {
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(OnSliderChanged);

            dragRelay = slider.GetComponent<SliderDragRelay>();
            if (dragRelay == null) dragRelay = slider.gameObject.AddComponent<SliderDragRelay>();
            dragRelay.Released += FlushSlider;
            EnsureSelectOnHover(slider);
        }

        if (toggle != null)
        {
            EnsureSelectOnHover(toggle);
            toggle.onValueChanged.AddListener(OnToggleChanged);
        }
    }

    private static void EnsureSelectOnHover(Selectable target)
    {
        if (target.GetComponent<SelectOnHover>() == null) target.gameObject.AddComponent<SelectOnHover>();
    }

    private void OnEnable()
    {
        Bind();
    }

    private void Start()
    {
        if (!ReferenceEquals(service, AudioServices.Volume)) Bind();
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Bind()
    {
        Unbind();
        service = AudioServices.Volume;
        service.VolumeChanged += Refresh;
        Refresh(animate: false);
    }

    private void Unbind()
    {
        if (service != null) service.VolumeChanged -= Refresh;
        service = null;
    }

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnSliderChanged);
        if (toggle != null) toggle.onValueChanged.RemoveListener(OnToggleChanged);
        if (dragRelay != null) dragRelay.Released -= FlushSlider;
    }

    private void OnSliderChanged(float value)
    {
        UpdateLabel(value);
        bool crossesZero = (value <= 0f) != (lastPushed <= 0f);
        if (IsDragging && !crossesZero && Mathf.Abs(value - lastPushed) < dragStep) return;
        PushVolume(value);
    }

    private void FlushSlider()
    {
        if (slider != null && !Mathf.Approximately(slider.value, lastPushed)) PushVolume(slider.value);
    }

    private void PushVolume(float value)
    {
        lastPushed = value;
        if (value > 0f) lastAudible = value;
        SetVolume(value);

        if (value <= 0f && GetEnabled()) SetEnabled(false);
        else if (value > 0f && !GetEnabled()) SetEnabled(true);
    }

    private void OnToggleChanged(bool isOn)
    {
        if (isOn && GetVolume() <= 0f) PushVolume(lastAudible > 0f ? lastAudible : unmuteVolume);
        else SetEnabled(isOn);
    }

    private void Refresh() => Refresh(animate: true);

    private void Refresh(bool animate)
    {
        float volume = GetVolume();
        bool isOn = GetEnabled();
        float shown = isOn ? volume : 0f;
        lastPushed = shown;
        if (volume > 0f) lastAudible = volume;

        if (toggle != null) toggle.SetIsOnWithoutNotify(isOn);

        if (IsDragging)
        {
            gliding = false;
            return;
        }

        if (slider == null)
        {
            UpdateLabel(shown);
            return;
        }

        bool needsGlide = animate && glideDuration > 0f && isActiveAndEnabled
            && !Mathf.Approximately(slider.value, shown);
        if (!needsGlide)
        {
            gliding = false;
            slider.SetValueWithoutNotify(shown);
            UpdateLabel(shown);
            return;
        }

        gliding = true;
        glideFrom = slider.value;
        glideTo = shown;
        glideProgress = 0f;
    }

    private void Update()
    {
        if (!gliding) return;
        if (IsDragging)
        {
            gliding = false;
            return;
        }

        glideProgress = Mathf.Min(1f, glideProgress + Time.unscaledDeltaTime / glideDuration);
        float eased = 1f - (1f - glideProgress) * (1f - glideProgress) * (1f - glideProgress);
        float value = Mathf.Lerp(glideFrom, glideTo, eased);

        slider.SetValueWithoutNotify(value);
        UpdateLabel(value);

        if (glideProgress >= 1f) gliding = false;
    }

    private void UpdateLabel(float volume)
    {
        if (valueLabel == null) return;

        int percent = Mathf.RoundToInt(volume * 100f);
        if (percent == shownPercent) return;

        shownPercent = percent;
        valueLabel.SetText(valueFormat, percent);
    }

    private IAudioVolumeService Volume => service ?? AudioServices.Volume;

    private float GetVolume() => Volume.GetVolume(channel);

    private void SetVolume(float value) => Volume.SetVolume(channel, value);

    private bool GetEnabled() => Volume.IsEnabled(channel);

    private void SetEnabled(bool isOn) => Volume.SetEnabled(channel, isOn);
}
