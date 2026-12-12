using System;
using UnityEngine;
using UnityEngine.Events;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    public class FocusAutoPause : MonoBehaviour
    {
        [SerializeField] private UnityEvent onPauseRequested;

        private bool wasFullScreen;

        public event Action PauseRequested;

        private void Start()
        {
            wasFullScreen = Screen.fullScreen;
        }

        private void Update()
        {
            bool fullScreen = Screen.fullScreen;
            if (wasFullScreen && !fullScreen) RequestPause();
            wasFullScreen = fullScreen;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) RequestPause();
        }

        protected virtual void OnPauseRequested() { }

        private void RequestPause()
        {
            OnPauseRequested();
            PauseRequested?.Invoke();
            onPauseRequested?.Invoke();
        }
    }
}
