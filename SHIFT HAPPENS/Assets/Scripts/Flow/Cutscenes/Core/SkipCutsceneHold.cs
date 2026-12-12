using UnityEngine;
using ShiftHappens.UI;

namespace ShiftHappens.Cutscenes
{
    [DisallowMultipleComponent]
    public class SkipCutsceneHold : MonoBehaviour
    {
        [SerializeField] private HoldToSkip hold;

        private ICutscenePlayer player;
        private Cutscene current;

        private void Start()
        {
            player = CutsceneServices.Player;
            player.Started += HandleStarted;
            player.Finished += HandleFinished;
            player.Paused += HandlePaused;
            player.Resumed += HandleResumed;
        }

        private void OnDestroy()
        {
            if (player == null) return;

            player.Started -= HandleStarted;
            player.Finished -= HandleFinished;
            player.Paused -= HandlePaused;
            player.Resumed -= HandleResumed;
        }

        private void HandleStarted(Cutscene cutscene)
        {
            current = cutscene;
            ShowIfSkippable();
        }

        private void HandlePaused()
        {
            hold.Hide();
        }

        private void HandleResumed()
        {
            ShowIfSkippable();
        }

        private void HandleFinished(Cutscene cutscene, CutsceneResult result)
        {
            current = null;
            hold.Hide();
        }

        private void ShowIfSkippable()
        {
            if (current != null && current.Skippable) hold.Show(current.SkipHoldDuration, player.Skip);
        }
    }
}
