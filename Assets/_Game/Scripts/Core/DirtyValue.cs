using System.Collections.Generic;

namespace Luo2.Core
{
    /// <summary>
    /// v51 HUD dirty-check cache: TrySet returns true only when the value
    /// actually changed since the last accepted write, so per-frame UI
    /// polling can skip string formatting and graphic writes when nothing
    /// changed. First TrySet always reports a change.
    /// </summary>
    public sealed class DirtyValue<T>
    {
        private bool _hasValue;
        private T _value;

        public bool TrySet(T value)
        {
            if (_hasValue && EqualityComparer<T>.Default.Equals(_value, value))
                return false;
            _hasValue = true;
            _value = value;
            return true;
        }

        public void Invalidate() => _hasValue = false;
    }
}
