using UnityEngine;

namespace ShiftHappens.UI
{
    public class QuitButton : UIButtonAction
    {
        protected override void Awake()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                gameObject.SetActive(false);
                return;
            }

            base.Awake();
        }

        protected override void Execute()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
