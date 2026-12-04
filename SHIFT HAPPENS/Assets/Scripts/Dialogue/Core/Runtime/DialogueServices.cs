using System;
using UnityEngine;

namespace ShiftHappens.Dialogue
{
    public static class DialogueServices
    {
        private static IDialoguePresenter presenter;

        public static event Action Started;
        public static event Action<int> LineStarted;
        public static event Action Closed;

        public static IDialoguePresenter Presenter => presenter ?? NullDialoguePresenter.Instance;

        public static bool IsAvailable => presenter != null;

        public static void Register(IDialoguePresenter dialoguePresenter)
        {
            Unhook(presenter);
            presenter = dialoguePresenter;
            Hook(presenter);
        }

        public static void Unregister(object owner)
        {
            if (!ReferenceEquals(presenter, owner)) return;

            Unhook(presenter);
            presenter = null;
        }

        private static void Hook(IDialoguePresenter target)
        {
            if (!(target is IDialogueEvents events)) return;

            events.Started += RaiseStarted;
            events.LineStarted += RaiseLineStarted;
            events.Closed += RaiseClosed;
        }

        private static void Unhook(IDialoguePresenter target)
        {
            if (!(target is IDialogueEvents events)) return;

            events.Started -= RaiseStarted;
            events.LineStarted -= RaiseLineStarted;
            events.Closed -= RaiseClosed;
        }

        private static void RaiseStarted() => Started?.Invoke();

        private static void RaiseLineStarted(int index) => LineStarted?.Invoke(index);

        private static void RaiseClosed() => Closed?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            presenter = null;
            Started = null;
            LineStarted = null;
            Closed = null;
        }
    }
}
