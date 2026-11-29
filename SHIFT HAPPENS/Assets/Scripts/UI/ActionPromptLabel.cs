using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public class ActionPromptLabel : MonoBehaviour
{
    [SerializeField] private InputActionReference action;
    [SerializeField] private LocalizedString format;

    private TMP_Text label;
    private InputPrompts prompts;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        prompts = InputPrompts.Instance;
        if (prompts != null) prompts.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (prompts != null) prompts.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (prompts == null) return;

        label.text = Formatted(prompts.GetLabel(action));
    }

    private string Formatted(string key)
    {
        string pattern = Translations.Get(format);
        return string.IsNullOrEmpty(pattern) ? key : string.Format(pattern, key);
    }
}
