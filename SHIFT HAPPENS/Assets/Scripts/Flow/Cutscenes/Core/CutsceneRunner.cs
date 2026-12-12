using System.Collections;

namespace ShiftHappens.Cutscenes
{
    public static class CutsceneRunner
    {
        public static IEnumerator PlayOnce(Cutscene cutscene) => PlayOnce(cutscene, CutsceneServices.Player, CutsceneServices.Progress);

        public static IEnumerator PlayOnce(Cutscene cutscene, ICutscenePlayer player, ICutsceneProgress progress)
        {
            if (cutscene == null || progress.HasSeen(cutscene)) yield break;

            CutsceneHandle playback = player.Play(cutscene);
            yield return playback;

            if (playback.Result == CutsceneResult.Completed || playback.Result == CutsceneResult.Skipped)
                progress.MarkSeen(cutscene);
        }
    }
}
