using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class DialogueBox : MonoBehaviour, IDialoguePresenter, IPointerClickHandler
{
    private const int AllCharacters = 99999;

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

    private IDialogueSource source;
    private int lineIndex;
    private DialogueEndMode endMode;
    private bool isTyping;
    private bool isHolding;
    private DialogueHandle activeHandle;
    private Coroutine typeRoutine;
    private ITokenResolver tokens;
    private ILineFormatter[] formatters;
    private bool formatChanged;
    private float speakerPortraitInset;
    private float linePortraitInset;

    public bool IsShowing => source != null;

    private bool IsLastLine => lineIndex >= source.LineCount - 1;

    private string CurrentLine => source.LineAt(lineIndex);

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

        tokens = InputPrompts.Instance;
        formatters = BuildFormatters();
        if (tokens != null) tokens.Changed += HandleFormatChanged;
        Translations.Changed += HandleTranslationsChanged;
    }

    private ILineFormatter[] BuildFormatters()
    {
        return new ILineFormatter[]
        {
            new TokenFormatter(tokens, HighlightFormatter.Marker),
            new HighlightFormatter(highlightColor)
        };
    }

    private void OnDisable()
    {
        advanceAction.action.performed -= HandleAdvance;
        if (tokens != null) tokens.Changed -= HandleFormatChanged;
        Translations.Changed -= HandleTranslationsChanged;

        typeRoutine = null;
        isTyping = false;
        if (lineText != null) lineText.maxVisibleCharacters = AllCharacters;
    }

    public DialogueHandle Play(IDialogueSource dialogue, Action finished = null, DialogueEndMode endMode = DialogueEndMode.WaitForAdvance)
    {
        if (dialogue == null || dialogue.LineCount == 0) return DialogueHandle.Completed(finished);

        return Begin(dialogue, finished, endMode);
    }

    private DialogueHandle TakeActiveHandle()
    {
        DialogueHandle handle = activeHandle;
        activeHandle = null;
        return handle;
    }

    private DialogueHandle Begin(IDialogueSource dialogue, Action finished, DialogueEndMode mode)
    {
        DialogueHandle previous = TakeActiveHandle();
        DialogueHandle handle = new DialogueHandle(finished);
        activeHandle = handle;

        StopTyping();
        source = dialogue;
        endMode = mode;
        isHolding = false;
        lineIndex = 0;

        Sprite portraitSprite = dialogue.Portrait;
        speakerText.text = dialogue.Speaker;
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
        if (Application.isPlaying) this.Play(previewDialogue);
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
        source = null;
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
        formatChanged = false;
        lineText.maxVisibleCharacters = 0;
        continueIndicator.SetActive(false);
        isTyping = true;
        typeRoutine = StartCoroutine(TypeLine());
    }

    private string FormatLine(string line)
    {
        foreach (ILineFormatter formatter in formatters) line = formatter.Format(line);
        return line;
    }

    private void HandleTranslationsChanged()
    {
        if (!IsShowing) return;

        speakerText.text = source.Speaker;
        HandleFormatChanged();
    }

    private void HandleFormatChanged()
    {
        if (!IsShowing) return;

        if (isTyping)
        {
            formatChanged = true;
            return;
        }

        lineText.text = FormatLine(CurrentLine);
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

        if (formatChanged)
        {
            formatChanged = false;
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
