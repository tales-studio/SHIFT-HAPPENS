using System;
using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class DialogueBox : MonoBehaviour, IDialoguePresenter, IPointerClickHandler
{
    private const int AllCharacters = 99999;
    private static readonly Regex HighlightPattern = new Regex(@"\*(.+?)\*");
    private static readonly Regex TokenPattern = new Regex(@"\{(\w+)\}");

    [SerializeField] private GameObject box;
    [SerializeField] private Image portrait;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private GameObject continueIndicator;
    [SerializeField, Min(1f)] private float charactersPerSecond = 40f;
    [SerializeField] private Color highlightColor = new Color(0.45f, 0.85f, 1f, 1f);
    [SerializeField] private DialogueData previewDialogue;
    [SerializeField] private float noPortraitInset = 60f;

    [Header("Input")]
    [SerializeField] private InputActionReference advanceAction;

    private DialogueData current;
    private string[] plainLines;
    private int lineIndex;
    private DialogueEndMode endMode;
    private bool isTyping;
    private bool isHolding;
    private DialogueHandle activeHandle;
    private Coroutine typeRoutine;
    private InputPrompts prompts;
    private bool promptsChanged;
    private float speakerPortraitInset;
    private float linePortraitInset;

    public bool IsShowing => current != null || plainLines != null;

    private bool IsPlain => plainLines != null;

    private int LineCount => IsPlain ? plainLines.Length : current.Lines.Length;

    private bool IsLastLine => lineIndex >= LineCount - 1;

    private string CurrentLine => IsPlain ? plainLines[lineIndex] : Translations.Get(current.Lines[lineIndex]);

    private void Awake()
    {
        box.SetActive(false);
        speakerPortraitInset = speakerText.rectTransform.offsetMin.x;
        linePortraitInset = lineText.rectTransform.offsetMin.x;
        DialogueServices.Register(this);
    }

    private void OnDestroy()
    {
        DialogueServices.Unregister(this);
    }

    private void OnEnable()
    {
        advanceAction.action.performed += HandleAdvance;

        prompts = InputPrompts.Instance;
        if (prompts != null) prompts.Changed += HandlePromptsChanged;
        Translations.Changed += HandleTranslationsChanged;
    }

    private void OnDisable()
    {
        advanceAction.action.performed -= HandleAdvance;
        if (prompts != null) prompts.Changed -= HandlePromptsChanged;
        Translations.Changed -= HandleTranslationsChanged;

        typeRoutine = null;
        isTyping = false;
        if (lineText != null) lineText.maxVisibleCharacters = AllCharacters;
    }

    public DialogueHandle Play(DialogueData data, Action finished = null, DialogueEndMode endMode = DialogueEndMode.WaitForAdvance)
    {
        if (data == null || data.Lines == null || data.Lines.Length == 0) return Skip(finished);

        current = data;
        plainLines = null;
        return Begin(Translations.Get(data.speakerName), data.portrait, finished, endMode);
    }

    public DialogueHandle PlayText(string speaker, string[] lines, Action finished = null)
    {
        if (lines == null || lines.Length == 0) return Skip(finished);

        current = null;
        plainLines = lines;
        return Begin(speaker, null, finished, DialogueEndMode.WaitForAdvance);
    }

    private static DialogueHandle Skip(Action finished)
    {
        return DialogueHandle.Completed(finished);
    }

    private DialogueHandle TakeActiveHandle()
    {
        DialogueHandle handle = activeHandle;
        activeHandle = null;
        return handle;
    }

    private DialogueHandle Begin(string speaker, Sprite portraitSprite, Action finished, DialogueEndMode mode)
    {
        DialogueHandle previous = TakeActiveHandle();
        DialogueHandle handle = new DialogueHandle(finished);
        activeHandle = handle;

        StopTyping();
        endMode = mode;
        isHolding = false;
        lineIndex = 0;

        speakerText.text = speaker;
        portrait.sprite = portraitSprite;
        portrait.enabled = portraitSprite != null;
        ApplyTextInset(portraitSprite != null);

        box.SetActive(true);
        ShowLine();

        previous?.End(DialogueEnd.Interrupted);
        return handle;
    }

    private void ApplyTextInset(bool hasPortrait)
    {
        SetLeftInset(speakerText.rectTransform, hasPortrait ? speakerPortraitInset : noPortraitInset);
        SetLeftInset(lineText.rectTransform, hasPortrait ? linePortraitInset : noPortraitInset);
    }

    private static void SetLeftInset(RectTransform rect, float inset)
    {
        rect.offsetMin = new Vector2(inset, rect.offsetMin.y);
    }

    [ContextMenu("Play Preview")]
    private void PlayPreview()
    {
        if (Application.isPlaying) Play(previewDialogue);
    }

    public void Hide(DialogueHandle handle)
    {
        if (handle == null || handle != activeHandle) return;

        HideBox();
    }

    private void HideBox()
    {
        DialogueHandle previous = TakeActiveHandle();

        StopTyping();
        current = null;
        plainLines = null;
        isHolding = false;
        box.SetActive(false);

        previous?.End(DialogueEnd.Interrupted);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Advance();
    }

    private void HandleAdvance(InputAction.CallbackContext context)
    {
        Advance();
    }

    private void Advance()
    {
        if (!IsShowing || isHolding) return;

        if (isTyping)
        {
            StopTyping();
            FinishTyping();
            return;
        }

        if (IsLastLine)
        {
            DialogueHandle handle = TakeActiveHandle();
            HideBox();
            handle?.End(DialogueEnd.Completed);
            return;
        }

        lineIndex++;
        ShowLine();
    }

    private void ShowLine()
    {
        lineText.text = FormatLine(CurrentLine);
        promptsChanged = false;
        lineText.maxVisibleCharacters = 0;
        continueIndicator.SetActive(false);
        isTyping = true;
        typeRoutine = StartCoroutine(TypeLine());
    }

    private string FormatLine(string line)
    {
        return ApplyHighlights(ApplyTokens(line));
    }

    private string ApplyTokens(string line)
    {
        if (prompts == null) return line;

        return TokenPattern.Replace(line, match =>
            prompts.TryGetLabel(match.Groups[1].Value, out string label) ? "*" + label + "*" : match.Value);
    }

    private void HandleTranslationsChanged()
    {
        if (current == null) return;

        speakerText.text = Translations.Get(current.speakerName);
        HandlePromptsChanged();
    }

    private void HandlePromptsChanged()
    {
        if (!IsShowing) return;

        if (isTyping)
        {
            promptsChanged = true;
            return;
        }

        lineText.text = FormatLine(CurrentLine);
    }

    private string ApplyHighlights(string line)
    {
        string hex = ColorUtility.ToHtmlStringRGBA(highlightColor);
        return HighlightPattern.Replace(line, "<color=#" + hex + ">$1</color>");
    }

    private IEnumerator TypeLine()
    {
        lineText.ForceMeshUpdate();
        int total = lineText.textInfo.characterCount;
        float shown = 0f;

        while (shown < total)
        {
            shown += charactersPerSecond * Time.deltaTime;
            lineText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
            yield return null;
        }

        typeRoutine = null;
        FinishTyping();
    }

    private void StopTyping()
    {
        if (typeRoutine == null) return;

        StopCoroutine(typeRoutine);
        typeRoutine = null;
    }

    private void FinishTyping()
    {
        isTyping = false;
        lineText.maxVisibleCharacters = AllCharacters;

        if (!IsShowing) return;

        if (promptsChanged)
        {
            promptsChanged = false;
            lineText.text = FormatLine(CurrentLine);
        }

        if (endMode == DialogueEndMode.HoldLastLine && IsLastLine)
        {
            isHolding = true;
            activeHandle?.End(DialogueEnd.Completed);
            return;
        }

        continueIndicator.SetActive(true);
    }
}
