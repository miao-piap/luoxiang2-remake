using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Luo2.Core;

namespace Luo2.UI
{
    /// <summary>
    /// Reliable direct pointer handler on visible uGUI buttons (>=144px touch targets).
    ///
    /// Press state is tracked per pointer (v49): the button stays
    /// pressed while any finger holds it and releases exactly once
    /// when the last finger lifts, slides off the button, is cancelled
    /// by the OS, the app loses focus, or the button is deactivated
    /// mid-press (dialogue / shop / panel hiding the touch layer).
    /// Without this, a deactivated-while-pressed pad never receives
    /// OnPointerUp and its held state sticks forever.
    /// </summary>
    public sealed class ActionPadButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action<bool> OnPressChanged;
        public Image backgroundImg;
        public Color idleColor = new Color(0.16f, 0.15f, 0.22f, 0.85f);
        public Color pressedColor = new Color(1f, 0.82f, 0.28f, 0.95f);

        private readonly PointerPressTracker _press = new PointerPressTracker();

        public bool IsPressed => _press.IsPressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_press.Press(eventData.pointerId))
                ApplyPressedVisual(true, notify: true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_press.Release(eventData.pointerId))
                ApplyPressedVisual(false, notify: true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Finger slid off the pad while holding: release instead of
            // staying "held" until an up event that may land elsewhere.
            if (_press.Release(eventData.pointerId))
                ApplyPressedVisual(false, notify: true);
        }

        /// <summary>Unconditional release (layer hidden, focus lost, reset).</summary>
        public void ForceRelease()
        {
            if (_press.ReleaseAll())
                ApplyPressedVisual(false, notify: true);
            else
                ApplyPressedVisual(false, notify: false);
        }

        private void OnDisable() => ForceRelease();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ForceRelease();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ForceRelease();
        }

        private void ApplyPressedVisual(bool pressed, bool notify)
        {
            if (backgroundImg != null)
                backgroundImg.color = pressed ? pressedColor : idleColor;
            transform.localScale = pressed ? Vector3.one * 0.93f : Vector3.one;
            if (notify)
                OnPressChanged?.Invoke(pressed);
        }
    }
}
