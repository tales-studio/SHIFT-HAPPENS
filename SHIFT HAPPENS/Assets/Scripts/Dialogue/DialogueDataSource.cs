using UnityEngine;

public sealed class DialogueDataSource : IDialogueSource
{
    private readonly DialogueData data;

    public DialogueDataSource(DialogueData data)
    {
        this.data = data;
    }

    public string Speaker => Translations.Get(data.speakerName);

    public Sprite Portrait => data.portrait;

    public int LineCount => data.Lines != null ? data.Lines.Length : 0;

    public string LineAt(int index) => Translations.Get(data.Lines[index]);
}
