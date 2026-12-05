using System;
using UnityEngine;

namespace ShiftHappens.Cutscenes
{
    public sealed class PlayerPrefsCutsceneProgress : ICutsceneProgress
    {
        private const string SeenKey = "ShiftHappens.Cutscenes.Seen";
        private const string LegacySeenKey = "cutscenes_seen";
        private const char Separator = ';';

        public PlayerPrefsCutsceneProgress()
        {
            MoveLegacyKey();
        }

        public bool HasSeen(Cutscene cutscene)
        {
            if (cutscene == null) return false;

            return Array.IndexOf(ReadSeenIds(), cutscene.Id) >= 0;
        }

        public void MarkSeen(Cutscene cutscene)
        {
            if (cutscene == null || HasSeen(cutscene)) return;

            string seen = PlayerPrefs.GetString(SeenKey, string.Empty);
            string updated = seen.Length == 0 ? cutscene.Id : seen + Separator + cutscene.Id;

            PlayerPrefs.SetString(SeenKey, updated);
            PlayerPrefs.Save();
        }

        public void Reset()
        {
            DeleteKeys();
            PlayerPrefs.Save();
        }

        private static void MoveLegacyKey()
        {
            if (!PlayerPrefs.HasKey(LegacySeenKey)) return;

            if (!PlayerPrefs.HasKey(SeenKey)) PlayerPrefs.SetString(SeenKey, PlayerPrefs.GetString(LegacySeenKey));
            PlayerPrefs.DeleteKey(LegacySeenKey);
            PlayerPrefs.Save();
        }

        private static string[] ReadSeenIds()
        {
            return PlayerPrefs.GetString(SeenKey, string.Empty).Split(Separator, StringSplitOptions.RemoveEmptyEntries);
        }

        private static void DeleteKeys()
        {
            PlayerPrefs.DeleteKey(SeenKey);
            PlayerPrefs.DeleteKey(LegacySeenKey);
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForEditorPlay()
        {
            DeleteKeys();
        }
#endif
    }
}
