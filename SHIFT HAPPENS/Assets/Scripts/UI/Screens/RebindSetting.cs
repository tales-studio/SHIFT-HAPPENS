using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;
using ShiftHappens.Input;
using ShiftHappens.Localization;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class RebindSetting : MonoBehaviour
{
    private const string MissingBinding = "-";

    [SerializeField] private InputActionReference action;
    [SerializeField] private string bindingId;
    [SerializeField] private TMP_Text valueLabel;
    [SerializeField] private LocalizedString waitingText;

    private IInputPrompts prompts;
    private bool waiting;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(StartRebind);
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
        if (waiting) InputServices.Bindings.CancelRebind();
    }

    private void StartRebind()
    {
        if (waiting || !action.TryGetAction(out InputAction target)) return;

        int index = BindingIndex(target);
        if (index < 0) return;

        waiting = true;
        valueLabel.text = Translations.GetOr(waitingText, MissingBinding);
        InputServices.Bindings.Rebind(target, index, HandleFinished);
    }

    private void HandleFinished()
    {
        waiting = false;
        Refresh();

        if (isActiveAndEnabled && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    private void Refresh()
    {
        if (waiting || valueLabel == null) return;

        valueLabel.text = CurrentBinding();
    }

    private string CurrentBinding()
    {
        if (!action.TryGetAction(out InputAction target)) return MissingBinding;

        int index = BindingIndex(target);
        return index >= 0 ? target.GetBindingDisplayString(index) : MissingBinding;
    }

    private int BindingIndex(InputAction target)
    {
        for (int i = 0; i < target.bindings.Count; i++)
            if (target.bindings[i].id.ToString() == bindingId) return i;

        return -1;
    }
}
