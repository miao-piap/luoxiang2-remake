using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Luo2.UI
{
    /// <summary>
    /// Reliable direct pointer handler on visible uGUI buttons (>=144px touch targets).
    /// </summary>
    public sealed class ActionPadButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action<bool> OnPressChanged;
        public Image backgroundImg;
        public Color idleColor = new Color(0.16f, 0.15f, 0.22f, 0.85f);
        public Color pressedColor = new Color(1f, 0.82f, 0.28f, 0.95f);

        public void OnPointerDown(PointerEventData eventData)
        {
            if (backgroundImg != null) backgroundImg.color = pressedColor;
            transform.localScale = Vector3.one * 0.93f;
            OnPressChanged?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (backgroundImg != null) backgroundImg.color = idleColor;
            transform.localScale = Vector3.one;
            OnPressChanged?.Invoke(false);
        }
    }
}
