using UnityEngine;
using ShiftHappens.Cutscenes;

[DisallowMultipleComponent]
public class CutsceneMusic : MonoBehaviour
{
    private ICutscenePlayer player;

    private void Start()
    {
        player = CutsceneServices.Player;
        player.Started += HandleStarted;
    }

    private void OnDestroy()
    {
        if (player != null) player.Started -= HandleStarted;
    }

    private void HandleStarted(Cutscene cutscene)
    {
        AudioServices.Music.StopMusic();
    }
}
