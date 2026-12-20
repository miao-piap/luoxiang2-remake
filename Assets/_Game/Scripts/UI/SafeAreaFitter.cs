using UnityEngine;

namespace Luo2.UI
{
    /// <summary>
    /// Adapts a full-screen RectTransform to Screen.safeArea with extra horizontal punch-hole padding
    /// so mobile camera cutouts never cover portraits, HP bars, or top-right buttons.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        public float minHorizontalInsetPx = 28f;
        public float minVerticalInsetPx = 14f;

        private RectTransform _rt;
        private Rect _lastSafe;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafe || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
                Apply();
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (Screen.width <= 0 || Screen.height <= 0) return;

            _lastSafe = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);

            float xMin = Mathf.Max(_lastSafe.xMin, minHorizontalInsetPx);
            float xMax = Mathf.Min(_lastSafe.xMax, Screen.width - minHorizontalInsetPx);
            float yMin = Mathf.Max(_lastSafe.yMin, minVerticalInsetPx);
            float yMax = Mathf.Min(_lastSafe.yMax, Screen.height - minVerticalInsetPx);

            _rt.anchorMin = new Vector2(xMin / Screen.width, yMin / Screen.height);
            _rt.anchorMax = new Vector2(xMax / Screen.width, yMax / Screen.height);
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
