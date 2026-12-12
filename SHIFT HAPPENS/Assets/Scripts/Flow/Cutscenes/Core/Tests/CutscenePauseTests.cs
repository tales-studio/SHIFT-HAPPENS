using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;

namespace ShiftHappens.Cutscenes.Tests
{
    public class CutscenePauseTests
    {
        private VideoCutscene cutscene;

        [SetUp]
        public void SetUp()
        {
            cutscene = ScriptableObject.CreateInstance<VideoCutscene>();
            cutscene.name = "TestCutscene";
        }

        [TearDown]
        public void TearDown()
        {
            if (cutscene != null) UnityEngine.Object.DestroyImmediate(cutscene);
        }

        [Test]
        public void Router_ForwardsPauseResumeRestartCancelAndEvents()
        {
            CutscenePlayerRouter router = new CutscenePlayerRouter();
            FakePlayer player = new FakePlayer();
            router.Add(player);

            int pausedEvents = 0;
            int resumedEvents = 0;
            CutsceneResult? finishedResult = null;

            router.Paused += () => pausedEvents++;
            router.Resumed += () => resumedEvents++;
            router.Finished += (_, result) => finishedResult = result;

            router.Play(cutscene);
            Assert.IsTrue(router.IsPlaying);
            Assert.IsFalse(router.IsPaused);

            router.Pause();
            Assert.IsTrue(router.IsPaused);
            Assert.AreEqual(1, pausedEvents);

            router.Resume();
            Assert.IsFalse(router.IsPaused);
            Assert.AreEqual(1, resumedEvents);

            router.Pause();
            router.Restart();
            Assert.IsFalse(router.IsPaused);
            Assert.AreEqual(1, player.RestartCount);
            Assert.AreEqual(2, resumedEvents);

            router.Pause();
            router.Cancel();
            Assert.IsFalse(router.IsPlaying);
            Assert.IsFalse(router.IsPaused);
            Assert.AreEqual(CutsceneResult.Cancelled, finishedResult);
        }

        [Test]
        public void Runner_PlayOnce_DoesNotMarkSeenWhenCancelled()
        {
            FakePlayer player = new FakePlayer();
            FakeProgress progress = new FakeProgress();

            IEnumerator routine = CutsceneRunner.PlayOnce(cutscene, player, progress);
            Assert.IsTrue(routine.MoveNext());

            player.Cancel();
            Assert.IsFalse(routine.MoveNext());
            Assert.IsFalse(progress.HasSeen(cutscene));
        }

        [Test]
        public void Runner_PlayOnce_MarksSeenWhenCompletedOrSkipped()
        {
            FakePlayer player = new FakePlayer();
            FakeProgress progress = new FakeProgress();

            IEnumerator routine = CutsceneRunner.PlayOnce(cutscene, player, progress);
            Assert.IsTrue(routine.MoveNext());

            player.Skip();
            Assert.IsFalse(routine.MoveNext());
            Assert.IsTrue(progress.HasSeen(cutscene));
        }

        private sealed class FakePlayer : ICutscenePlayer
        {
            private CutsceneHandle handle;

            public bool IsPlaying => handle != null;
            public bool IsPaused { get; private set; }
            public int RestartCount { get; private set; }

            public event Action<Cutscene> Started;
            public event Action<Cutscene, CutsceneResult> Finished;
            public event Action Paused;
            public event Action Resumed;

            public bool CanPlay(Cutscene candidate) => candidate != null;

            public CutsceneHandle Play(Cutscene candidate)
            {
                handle = new CutsceneHandle(candidate);
                IsPaused = false;
                Started?.Invoke(candidate);
                return handle;
            }

            public void Pause()
            {
                if (!IsPlaying || IsPaused) return;

                IsPaused = true;
                Paused?.Invoke();
            }

            public void Resume()
            {
                if (!IsPaused) return;

                IsPaused = false;
                Resumed?.Invoke();
            }

            public void Restart()
            {
                if (!IsPlaying) return;

                bool wasPaused = IsPaused;
                IsPaused = false;
                RestartCount++;
                if (wasPaused) Resumed?.Invoke();
            }

            public void Skip()
            {
                if (!IsPlaying || IsPaused) return;

                Complete(CutsceneResult.Skipped);
            }

            public void Cancel()
            {
                if (!IsPlaying) return;

                Complete(CutsceneResult.Cancelled);
            }

            private void Complete(CutsceneResult result)
            {
                CutsceneHandle current = handle;
                handle = null;
                IsPaused = false;
                current.Complete(result);
                Finished?.Invoke(current.Cutscene, result);
            }
        }

        private sealed class FakeProgress : ICutsceneProgress
        {
            private bool seen;

            public bool HasSeen(Cutscene candidate) => seen;
            public void MarkSeen(Cutscene candidate) => seen = true;
            public void Reset() => seen = false;
        }
    }
}
