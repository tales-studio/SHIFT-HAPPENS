using System;
using UnityEngine;

public sealed class TextDialogueSource : IDialogueSource
{
    private readonly Func<string> speaker;
    private readonly Func<string>[] lines;

    public TextDialogueSource(Func<string> speaker, params Func<string>[] lines)
    {
        this.speaker = speaker;
        this.lines = lines ?? Array.Empty<Func<string>>();
    }

    public string Speaker => speaker != null ? speaker() : string.Empty;

    public Sprite Portrait => null;

    public int LineCount => lines.Length;

    public string LineAt(int index) => lines[index]();
}
