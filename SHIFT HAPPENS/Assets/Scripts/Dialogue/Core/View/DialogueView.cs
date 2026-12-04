using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.Dialogue
{
    [DisallowMultipleComponent]
    public class DialogueView : MonoBehaviour, IDialogueView
    {
        [SerializeField] private GameObject box;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text lineText;
        [SerializeField] private GameObject continueIndicator;
        [SerializeField] private Typewriter typewriter;
        [SerializeField] private float noPortraitInset = 60f;

        private float speakerPortraitInset;
        private float linePortraitInset;

        public event Action TypingFinished;

        public bool IsTyping => typewriter.IsTyping;

        private void Awake()
        {
            box.SetActive(false);
            speakerPortraitInset = speakerText.rectTransform.offsetMin.x;
            linePortraitInset = lineText.rectTransform.offsetMin.x;
        }

        private void OnEnable()
        {
            typewriter.Finished += HandleTypingFinished;
        }

        private void OnDisable()
        {
            typewriter.Finished -= HandleTypingFinished;
        }

        public void Open()
        {
            typewriter.Stop();
            box.SetActive(true);
        }

        public void SetSpeaker(string speaker, Sprite portraitSprite)
        {
            speakerText.text = speaker;
            portrait.sprite = portraitSprite;
            portrait.enabled = portraitSprite != null;
            ApplyTextInset(portraitSprite != null);
        }

        public void TypeLine(string text)
        {
            typewriter.Type(text);
        }

        public void SetLine(string text)
        {
            lineText.text = text;
        }

        public void CompleteTyping()
        {
            typewriter.Complete();
        }

        public void ShowContinue(bool visible)
        {
            continueIndicator.SetActive(visible);
        }

        public void Close()
        {
            typewriter.Stop();
            box.SetActive(false);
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

        private void HandleTypingFinished()
        {
            TypingFinished?.Invoke();
        }
    }
}
