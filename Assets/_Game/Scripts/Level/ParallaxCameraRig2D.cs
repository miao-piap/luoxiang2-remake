using UnityEngine;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Enforces landscape-only orientation on Android, adapts framing cleanly for ultrawide
    /// 20:9 / 21:9 mobile screens (e.g. 2400x1080) without ever exposing background edges,
    /// and drives multi-layer 2D parallax scrolling.
    /// </summary>
    public sealed class ParallaxCameraRig2D : MonoBehaviour
    {
        [System.Serializable]
        public struct ParallaxLayer
        {
            public Transform layerRoot;
            [Range(0f, 1.2f)] public float parallaxFactor;
            public float baseX;
        }

        public Camera targetCamera;
        public float minWorldX = 0f;
        public float maxWorldX = 57.6f;
        public float fixedCameraY = 0f;
        public float baseOrthoSize = 5.4f;
        public ParallaxLayer[] layers;

        private float _currentX;
        private float _focusZoomDelta;
        private float _focusZoomTimer;
        private float _focusZoomDuration = 0.5f;

        public void TriggerFocusZoom(float zoomDelta, float duration)
        {
            _focusZoomDelta = zoomDelta;
            _focusZoomDuration = Mathf.Max(0.1f, duration);
            _focusZoomTimer = _focusZoomDuration;
        }

        private void Awake()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            if (Screen.height > Screen.width)
                Screen.orientation = ScreenOrientation.LandscapeLeft;

            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            UpdateAspectOrthoSize();
            _currentX = transform.position.x;
        }

        private void UpdateAspectOrthoSize()
        {
            if (targetCamera == null) return;
            targetCamera.orthographic = true;
            float aspect = targetCamera.aspect;
            float size = aspect > 1.95f ? 5.05f : baseOrthoSize;
            // Clamp orthoSize against active stage width so wide/maximized windows NEVER leak outside background edges!
            float stageWidth = maxWorldX - minWorldX;
            if (stageWidth > 0.5f && aspect > 0.1f)
                size = Mathf.Min(size, stageWidth / (2f * aspect));
            if (_focusZoomTimer > 0f)
            {
                _focusZoomTimer = Mathf.Max(0f, _focusZoomTimer - Time.unscaledDeltaTime);
                float t = _focusZoomTimer / _focusZoomDuration;
                size += _focusZoomDelta * Mathf.Sin(t * Mathf.PI * 0.5f);
            }
            targetCamera.orthographicSize = size;
        }

        public void SetStageBounds(float minX, float maxX)
        {
            minWorldX = minX;
            maxWorldX = maxX;
            _currentX = ClampCameraX(_currentX);
        }

        public void SnapToHero()
        {
            UpdateAspectOrthoSize();
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null)
            {
                _currentX = ClampCameraX(hero.transform.position.x + 1.4f);
                ApplyTransform();
            }
        }

        private void LateUpdate()
        {
            UpdateAspectOrthoSize();
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null)
            {
                float desiredX = ClampCameraX(hero.transform.position.x + hero.Facing * 1.15f);
                _currentX = Mathf.Lerp(_currentX, desiredX, 1f - Mathf.Exp(-7.5f * Time.deltaTime));
            }
            // ALWAYS re-clamp every frame even when Time.timeScale == 0f (resizing/maximizing during frozen tutorials!)
            _currentX = ClampCameraX(_currentX);
            ApplyTransform();
        }

        private float ClampCameraX(float rawX)
        {
            float halfW = targetCamera != null ? targetCamera.orthographicSize * targetCamera.aspect : 9.6f;
            float lo = minWorldX + halfW;
            float hi = Mathf.Max(lo, maxWorldX - halfW);
            return Mathf.Clamp(rawX, lo, hi);
        }

        private void ApplyTransform()
        {
            float sx = GameFeelDirector.Instance != null ? GameFeelDirector.Instance.ShakeOffsetX : 0f;
            float sy = GameFeelDirector.Instance != null ? GameFeelDirector.Instance.ShakeOffsetY : 0f;
            transform.position = new Vector3(_currentX + sx, fixedCameraY + sy, -10f);

            if (layers != null)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i].layerRoot == null) continue;
                    Vector3 lp = layers[i].layerRoot.position;
                    lp.x = layers[i].baseX + _currentX * layers[i].parallaxFactor;
                    layers[i].layerRoot.position = lp;
                }
            }
        }
    }
}
