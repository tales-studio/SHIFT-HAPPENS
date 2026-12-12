using System;
using System.Collections;
using UnityEngine;

namespace ShiftHappens.Cutscenes
{
    public abstract class CutscenePlayerBase<T> : MonoBehaviour, ICutscenePlayer where T : Cutscene
    {
        [SerializeField, Min(0.1f)] private float prepareTimeout = 10f;

        private CutsceneHandle handle;
        private Coroutine routine;
        private bool started;
        private bool finished;
        private bool quitting;
        private bool timeScaleFrozen;
        private float savedTimeScale = 1f;
        private CutsceneResult result;

        public bool IsPlaying => handle != null;
        public bool IsPaused { get; private set; }

        protected abstract bool IsPrepared { get; }

        private string LogPrefix => GetType().Name + ": ";

        public event Action<Cutscene> Started;
        public event Action<Cutscene, CutsceneResult> Finished;
        public event Action Paused;
        public event Action Resumed;

        protected virtual void Awake()
        {
            Application.quitting += HandleQuitting;
            CutsceneServices.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (IsPlaying) Abort(CutsceneResult.Failed);
        }

        protected virtual void OnDestroy()
        {
            RestoreTimeScale();
            Application.quitting -= HandleQuitting;
            CutsceneServices.Unregister(this);
        }

        public bool CanPlay(Cutscene cutscene) => cutscene is T;

        public CutsceneHandle Play(Cutscene cutscene)
        {
            if (cutscene == null) return CutsceneHandle.Failed(null);

            if (IsPlaying)
            {
                Debug.LogWarning(LogPrefix + cutscene.name + " was asked to play while another cutscene is playing.", cutscene);
                return CutsceneHandle.Failed(cutscene);
            }

            if (!(cutscene is T typed) || !HasContent(typed))
            {
                Debug.LogWarning(LogPrefix + cutscene.name + " has nothing to play.", cutscene);
                return CutsceneHandle.Failed(cutscene);
            }

            if (!isActiveAndEnabled)
            {
                Debug.LogWarning(LogPrefix + cutscene.name + " was asked to play while the player is disabled.", cutscene);
                return CutsceneHandle.Failed(cutscene);
            }

            handle = new CutsceneHandle(cutscene);
            started = false;
            finished = false;
            IsPaused = false;
            routine = StartCoroutine(PlayRoutine(typed));
            return handle;
        }

        public void Pause()
        {
            if (!started || finished || IsPaused) return;

            IsPaused = true;
            FreezeTimeScale();
            PausePlayback();
            Paused?.Invoke();
        }

        public void Resume()
        {
            if (!IsPaused) return;

            IsPaused = false;
            RestoreTimeScale();
            ResumePlayback();
            Resumed?.Invoke();
        }

        public void Restart()
        {
            if (!started || finished) return;

            bool wasPaused = IsPaused;
            IsPaused = false;
            RestoreTimeScale();
            RestartPlayback();
            if (wasPaused) Resumed?.Invoke();
        }

        public void Skip()
        {
            if (!IsPlaying || IsPaused || !handle.Cutscene.Skippable) return;

            End(CutsceneResult.Skipped);
        }

        public void Cancel()
        {
            if (!IsPlaying) return;

            Abort(CutsceneResult.Cancelled);
        }

        protected void End(CutsceneResult endResult)
        {
            if (finished) return;

            finished = true;
            result = endResult;
        }

        protected abstract bool HasContent(T cutscene);
        protected abstract void BeginPreparing(T cutscene);
        protected abstract void BeginPlayback(T cutscene);
        protected abstract void PausePlayback();
        protected abstract void ResumePlayback();
        protected abstract void RestartPlayback();
        protected abstract void StopPlayback();

        private IEnumerator PlayRoutine(T cutscene)
        {
            ICutsceneTransition transition = CutsceneServices.Transition;
            float prepareStart = Time.unscaledTime;

            BeginPreparing(cutscene);
            yield return transition.FadeOut();
            yield return WaitUntilPrepared(cutscene, prepareStart);

            if (!finished)
            {
                BeginPlayback(cutscene);
                started = true;
                Started?.Invoke(cutscene);

                yield return transition.FadeIn();

                while (!finished) yield return null;

                yield return transition.FadeOut();
            }

            routine = null;
            Finish();
        }

        private IEnumerator WaitUntilPrepared(T cutscene, float prepareStart)
        {
            while (!IsPrepared && !finished)
            {
                if (Time.unscaledTime - prepareStart >= prepareTimeout) TimeOutPrepare(cutscene);
                yield return null;
            }
        }

        private void TimeOutPrepare(T cutscene)
        {
            Debug.LogError(LogPrefix + cutscene.name + " did not finish preparing within " + prepareTimeout + "s.", cutscene);
            End(CutsceneResult.Failed);
        }

        private void Abort(CutsceneResult endResult)
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;

            End(endResult);
            Finish();
        }

        private void Finish()
        {
            CutsceneHandle finishedHandle = handle;
            bool announce = started && !quitting;

            IsPaused = false;
            RestoreTimeScale();
            StopPlayback();

            handle = null;
            started = false;

            finishedHandle.Complete(result);
            if (announce) Finished?.Invoke(finishedHandle.Cutscene, result);
        }

        private void FreezeTimeScale()
        {
            if (timeScaleFrozen) return;

            savedTimeScale = Time.timeScale;
            timeScaleFrozen = true;
            Time.timeScale = 0f;
        }

        private void RestoreTimeScale()
        {
            if (!timeScaleFrozen) return;

            timeScaleFrozen = false;
            Time.timeScale = savedTimeScale;
        }

        private void HandleQuitting()
        {
            quitting = true;
        }
    }
}
