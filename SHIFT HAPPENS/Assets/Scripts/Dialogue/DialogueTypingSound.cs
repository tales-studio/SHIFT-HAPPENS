using ShiftHappens.Dialogue;
using UnityEngine;

[DisallowMultipleComponent]
public class DialogueTypingSound : MonoBehaviour
{
    [SerializeField] private Typewriter typewriter;
    [SerializeField] private SoundId sound = SoundId.None;
    [SerializeField, Min(1)] private int everyCharacters = 3;

    private int counter;

    private void OnEnable()
    {
        typewriter.CharacterRevealed += HandleCharacterRevealed;
    }

    private void OnDisable()
    {
        typewriter.CharacterRevealed -= HandleCharacterRevealed;
    }

    private void HandleCharacterRevealed(char character)
    {
        if (sound == SoundId.None || char.IsWhiteSpace(character)) return;
        if (counter++ % everyCharacters != 0) return;

        AudioServices.Sfx.Play(sound);
    }
}
