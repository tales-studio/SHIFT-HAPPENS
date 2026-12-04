using UnityEngine;

namespace ShiftHappens.Sequences
{
    [CreateAssetMenu(fileName = "TutorialProgress", menuName = "Shift Happens/Tutorial Progress")]
    public class TutorialProgress : ScriptableObject, ITutorialProgress
    {
        [SerializeField] private string saveKey = "tutorial_seen";
        [SerializeField] private bool resetWhenEditorPlays = true;

        public bool HasSeen => PlayerPrefs.GetInt(saveKey, 0) == 1;

        public void MarkSeen()
        {
            PlayerPrefs.SetInt(saveKey, 1);
            PlayerPrefs.Save();
        }

        public void Reset()
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }

    #if UNITY_EDITOR
        private void OnEnable() => UnityEditor.EditorApplication.playModeStateChanged += HandlePlayModeChanged;

        private void OnDisable() => UnityEditor.EditorApplication.playModeStateChanged -= HandlePlayModeChanged;

        private void HandlePlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingEditMode && resetWhenEditorPlays) Reset();
        }
    #endif
    }
}
