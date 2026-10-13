using System;
using System.Collections.Generic;

namespace Blocks.Gameplay.Core
{
    /// <summary>A local value that notifies listeners when it changes.</summary>
    public sealed class ObservableValue<T>
    {
        private T value;
        public event Action<T, T> OnValueChanged;
        public ObservableValue(T initialValue = default) { value = initialValue; }
        public T Value
        {
            get => value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(this.value, value)) return;
                T previous = this.value;
                this.value = value;
                OnValueChanged?.Invoke(previous, value);
            }
        }
    }
}
