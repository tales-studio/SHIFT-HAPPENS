using System;

public interface ICutscenePlayer
{
    bool IsPlaying { get; }

    event Action<Cutscene> Started;
    event Action<Cutscene, CutsceneResult> Finished;

    CutsceneHandle Play(Cutscene cutscene);
    void Skip();
}
