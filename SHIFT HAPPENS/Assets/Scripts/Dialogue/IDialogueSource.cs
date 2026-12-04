using UnityEngine;

public interface IDialogueSource
{
    string Speaker { get; }
    Sprite Portrait { get; }
    int LineCount { get; }

    string LineAt(int index);
}
