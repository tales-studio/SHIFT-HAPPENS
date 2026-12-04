using System;

public interface IPauseService
{
    bool IsPaused { get; }

    void Pause();
    void Resume();

    event Action OnPaused;
    event Action OnResumed;
}
