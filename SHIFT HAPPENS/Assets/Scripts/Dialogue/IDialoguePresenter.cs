using System;

public interface IDialoguePresenter
{
    bool IsShowing { get; }

    void Play(DialogueData data, Action finished = null, bool holdLast = false);
    void PlayText(string speaker, string[] lines, Action finished = null);
    void Hide();
}
