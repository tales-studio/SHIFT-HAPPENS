using UnityEngine;

public static class CutsceneServices
{
    private static ICutscenePlayer player;
    private static ICutsceneProgress progress;
    private static ICutsceneTransition transition;

    public static ICutscenePlayer Player => player ?? NullCutscenePlayer.Instance;
    public static ICutsceneProgress Progress => progress ??= new PlayerPrefsCutsceneProgress();
    public static ICutsceneTransition Transition => transition ?? NullCutsceneTransition.Instance;

    public static void Register(ICutscenePlayer cutscenePlayer)
    {
        player = cutscenePlayer;
    }

    public static void Register(ICutsceneProgress cutsceneProgress)
    {
        progress = cutsceneProgress;
    }

    public static void Register(ICutsceneTransition cutsceneTransition)
    {
        transition = cutsceneTransition;
    }

    public static void Unregister(object owner)
    {
        if (ReferenceEquals(player, owner)) player = null;
        if (ReferenceEquals(progress, owner)) progress = null;
        if (ReferenceEquals(transition, owner)) transition = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        player = null;
        progress = null;
        transition = null;
    }
}
