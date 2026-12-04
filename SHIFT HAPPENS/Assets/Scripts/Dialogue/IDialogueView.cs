using System;
using UnityEngine;

public interface IDialogueView
{
    event Action TypingFinished;

    bool IsTyping { get; }

    void Open();
    void SetSpeaker(string speaker, Sprite portrait);
    void TypeLine(string text);
    void SetLine(string text);
    void CompleteTyping();
    void ShowContinue(bool visible);
    void Close();
}
