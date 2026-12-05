using System;

public sealed class NullCutscenePlayer : ICutscenePlayer
{
    public static readonly NullCutscenePlayer Instance = new NullCutscenePlayer();

    private NullCutscenePlayer() { }

    public bool IsPlaying => false;

    public event Action<Cutscene> Started { add { } remove { } }
    public event Action<Cutscene, CutsceneResult> Finished { add { } remove { } }

    public CutsceneHandle Play(Cutscene cutscene) => CutsceneHandle.Failed(cutscene);
    public void Skip() { }
}
