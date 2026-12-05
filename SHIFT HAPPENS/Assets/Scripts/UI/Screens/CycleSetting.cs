using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ShiftHappens.Localization;

[RequireComponent(typeof(Button))]
public abstract class CycleSetting : MonoBehaviour, IMoveHandler
{
    [SerializeField] private TMP_Text valueLabel;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    private Button button;

    protected virtual void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(Next);
        if (previousButton != null) previousButton.onClick.AddListener(Previous);
        if (nextButton != null) nextButton.onClick.AddListener(Next);
    }

    protected virtual void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(Next);
        if (previousButton != null) previousButton.onClick.RemoveListener(Previous);
        if (nextButton != null) nextButton.onClick.RemoveListener(Next);
    }

    protected virtual void OnEnable()
    {
        Translations.Changed += Refresh;
        Refresh();
    }

    protected virtual void OnDisable()
    {
        Translations.Changed -= Refresh;
    }

    public void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left) Step(-1);
        else if (eventData.moveDir == MoveDirection.Right) Step(1);
    }

    protected Button MainButton => button != null ? button : GetComponent<Button>();

    protected void Refresh()
    {
        if (valueLabel != null) valueLabel.text = CurrentText();
    }

    protected void SetInteractable(bool interactable)
    {
        MainButton.interactable = interactable;
        if (previousButton != null) previousButton.interactable = interactable;
        if (nextButton != null) nextButton.interactable = interactable;
    }

    protected abstract void Step(int direction);

    protected abstract string CurrentText();

    private void Next() => Step(1);

    private void Previous() => Step(-1);
}
