using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using ShiftHappens.Input;

[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public class ActionPromptLabel : MonoBehaviour
{
    [SerializeField] private InputActionReference action;
    [SerializeField] private LocalizedString format;
    [SerializeField] private LocalizedString keyboardMouseFormat;

    private TMP_Text label;
    private IInputPrompts prompts;

    private bool UsesKeyboardMouseFormat => InputServices.Device.Current == InputDeviceKind.KeyboardMouse && !keyboardMouseFormat.IsEmpty;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        prompts = InputServices.Prompts;
        prompts.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        prompts.Changed -= Refresh;
    }

    private void Refresh()
    {
        label.text = UsesKeyboardMouseFormat ? Translations.Get(keyboardMouseFormat) : Formatted(prompts.GetLabel(action));
    }

    private string Formatted(string key)
    {
        string pattern = Translations.Get(format);
        return string.IsNullOrEmpty(pattern) ? key : string.Format(pattern, key);
    }
}
