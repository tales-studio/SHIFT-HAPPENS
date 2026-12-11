using System;
using System.Collections.Generic;

namespace ShiftHappens.UI
{
    public sealed class ObservableValue<T>
    {
        private T value;

        public event Action<T> Changed;

        public ObservableValue(T initialValue = default)
        {
            value = initialValue;
        }

        public T Value
        {
            get => value;
            set => Set(value);
        }

        public bool Set(T newValue)
        {
            if (EqualityComparer<T>.Default.Equals(value, newValue)) return false;

            value = newValue;
            Changed?.Invoke(value);
            return true;
        }

        public void SetWithoutNotify(T newValue)
        {
            value = newValue;
        }

        public void Notify()
        {
            Changed?.Invoke(value);
        }

        public void Subscribe(Action<T> listener, bool notifyImmediately = true)
        {
            if (listener == null) return;

            Changed += listener;
            if (notifyImmediately) listener(value);
        }

        public void Unsubscribe(Action<T> listener)
        {
            if (listener != null) Changed -= listener;
        }

        public void ClearListeners()
        {
            Changed = null;
        }
    }
}
