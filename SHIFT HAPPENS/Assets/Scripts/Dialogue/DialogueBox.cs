using ShiftHappens.Dialogue;
using UnityEngine;
using ShiftHappens.Input;
using ShiftHappens.Localization;

[DisallowMultipleComponent]
public class DialogueBox : MonoBehaviour
{
    [SerializeField] private DialogueView view;
    [SerializeField] private DialogueInput input;
    [SerializeField] private Color highlightColor = new Color(0.45f, 0.85f, 1f, 1f);
    [SerializeField] private DialogueData previewDialogue;

    private DialogueRunner runner;
    private ITokenResolver tokens;

    private void Awake()
    {
        runner = new DialogueRunner(view);
        DialogueServices.Register(runner);
    }

    private void OnDestroy()
    {
        DialogueServices.Unregister(runner);
    }

    private void OnEnable()
    {
        tokens = new CompositeTokenResolver(new PromptTokenResolver(InputServices.Prompts), new ShiftTokenResolver());
        runner.SetFormatters(BuildFormatters());

        input.AdvanceRequested += runner.Advance;
        tokens.Changed += runner.Refresh;
        Translations.Changed += runner.Refresh;
    }

    private void OnDisable()
    {
        input.AdvanceRequested -= runner.Advance;
        tokens.Changed -= runner.Refresh;
        Translations.Changed -= runner.Refresh;
    }

    private ILineFormatter[] BuildFormatters()
    {
        return new ILineFormatter[]
        {
            new TokenFormatter(tokens, HighlightFormatter.Marker),
            new HighlightFormatter(highlightColor)
        };
    }

    [ContextMenu("Play Preview")]
    private void PlayPreview()
    {
        if (Application.isPlaying) runner.Play(previewDialogue);
    }
}
