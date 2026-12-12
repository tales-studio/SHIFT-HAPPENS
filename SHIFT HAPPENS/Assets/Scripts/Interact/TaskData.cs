using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "NewTask", menuName = "Shift Happens/Task Data")]
public class TaskData : ScriptableObject
{
        public LocalizedString displayName;
        public Sprite icon;
        public bool expires;
        public float expirationSeconds;
        public float anxietyOnFail;
        public float reliefOnComplete;

        [Range(0f, 1f)] public float spawnChance = 0.2f;

        [Min(0f)] public float minutesGainedOnComplete = 15f;

        public SoundId completeSound = SoundId.None;
}
