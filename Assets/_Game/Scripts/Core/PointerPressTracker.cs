using System.Collections.Generic;

namespace Luo2.Core
{
    /// <summary>
    /// Tracks which pointers currently hold one on-screen button.
    ///
    /// A button is pressed while at least one pointer holds it; each
    /// method reports whether the aggregate pressed state flipped, so
    /// callers fire press/release exactly once per transition. This is
    /// what keeps multi-touch (second finger down, first finger up),
    /// slide-out, touch cancel and focus loss from leaving a button
    /// stuck in the pressed state: every exit path releases by pointer
    /// id, and <see cref="ReleaseAll"/> is the unconditional reset.
    /// </summary>
    public sealed class PointerPressTracker
    {
        private readonly HashSet<int> _pointers = new HashSet<int>();

        public bool IsPressed => _pointers.Count > 0;
        public int PointerCount => _pointers.Count;

        /// <returns>True when this press flipped the button to pressed.</returns>
        public bool Press(int pointerId)
        {
            bool wasPressed = IsPressed;
            _pointers.Add(pointerId);
            return !wasPressed && IsPressed;
        }

        /// <returns>True when this release flipped the button to released.</returns>
        public bool Release(int pointerId)
        {
            bool wasPressed = IsPressed;
            _pointers.Remove(pointerId);
            return wasPressed && !IsPressed;
        }

        /// <returns>True when the button was pressed and is now released.</returns>
        public bool ReleaseAll()
        {
            bool wasPressed = IsPressed;
            _pointers.Clear();
            return wasPressed;
        }
    }
}
