using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.Cutscenes
{
    public sealed class CutscenePlayerRouter : ICutscenePlayer, IPlaybackClock
    {
        private readonly List<ICutscenePlayer> players = new List<ICutscenePlayer>();

        public bool IsPlaying => PlayingPlayer != null;
        public double PlaybackTime => PlayingPlayer is IPlaybackClock clock ? clock.PlaybackTime : 0d;

        private ICutscenePlayer PlayingPlayer => players.Find(player => player.IsPlaying);

        public event Action<Cutscene> Started;
        public event Action<Cutscene, CutsceneResult> Finished;

        public void Add(ICutscenePlayer player)
        {
            if (player == null || ReferenceEquals(player, this) || players.Contains(player)) return;

            players.Add(player);
            player.Started += HandleStarted;
            player.Finished += HandleFinished;
        }

        public void Remove(ICutscenePlayer player)
        {
            if (!players.Remove(player)) return;

            player.Started -= HandleStarted;
            player.Finished -= HandleFinished;
        }

        public bool CanPlay(Cutscene cutscene) => PlayerFor(cutscene) != null;

        public CutsceneHandle Play(Cutscene cutscene)
        {
            if (cutscene == null) return CutsceneHandle.Failed(null);

            if (IsPlaying)
            {
                Debug.LogWarning("CutscenePlayerRouter: " + cutscene.name + " was asked to play while another cutscene is playing.", cutscene);
                return CutsceneHandle.Failed(cutscene);
            }

            ICutscenePlayer player = PlayerFor(cutscene);
            if (player == null)
            {
                Debug.LogWarning("CutscenePlayerRouter: no registered player can play " + cutscene.name + ".", cutscene);
                return CutsceneHandle.Failed(cutscene);
            }

            return player.Play(cutscene);
        }

        public void Skip()
        {
            ICutscenePlayer player = PlayingPlayer;
            if (player != null) player.Skip();
        }

        private ICutscenePlayer PlayerFor(Cutscene cutscene) => cutscene != null ? players.Find(player => player.CanPlay(cutscene)) : null;

        private void HandleStarted(Cutscene cutscene)
        {
            Started?.Invoke(cutscene);
        }

        private void HandleFinished(Cutscene cutscene, CutsceneResult result)
        {
            Finished?.Invoke(cutscene, result);
        }
    }
}
