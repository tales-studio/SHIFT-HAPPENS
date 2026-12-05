using System;

namespace ShiftHappens.Cutscenes
{
    public interface ICutscenePlayer
    {
        bool IsPlaying { get; }

        event Action<Cutscene> Started;
        event Action<Cutscene, CutsceneResult> Finished;

        bool CanPlay(Cutscene cutscene);
        CutsceneHandle Play(Cutscene cutscene);
        void Skip();
    }
}
