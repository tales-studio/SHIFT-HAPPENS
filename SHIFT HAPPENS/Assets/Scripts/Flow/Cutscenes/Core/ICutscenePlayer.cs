using System;

namespace ShiftHappens.Cutscenes
{
    public interface ICutscenePlayer
    {
        bool IsPlaying { get; }
        bool IsPaused { get; }

        event Action<Cutscene> Started;
        event Action<Cutscene, CutsceneResult> Finished;
        event Action Paused;
        event Action Resumed;

        bool CanPlay(Cutscene cutscene);
        CutsceneHandle Play(Cutscene cutscene);
        void Pause();
        void Resume();
        void Restart();
        void Skip();
        void Cancel();
    }
}
