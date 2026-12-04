using ShiftHappens.Sequences;
using UnityEngine;

public class PlaySoundStep : SequenceStep
{
    [SerializeField] private SoundId sound = SoundId.None;

    protected override void OnEnter()
    {
        AudioServices.Sfx.Play(sound);
        Complete();
    }
}
