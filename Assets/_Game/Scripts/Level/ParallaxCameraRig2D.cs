using UnityEngine;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Enforces landscape orientation on mobile, smoothly tracks the active hero within clamped
    /// stage bounds (never leaking empty edges), and drives multi-layer 2D parallax backgrounds.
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
        public float orthoSize = 5.4f;
        public ParallaxLayer[] layers;

        private float _currentX;

        private void Awake()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            if (Screen.height > Screen.width)
                Screen.orientation = ScreenOrientation.LandscapeLeft;

            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (targetCamera != null)
            {
                targetCamera.orthographic = true;
                targetCamera.orthographicSize = orthoSize;
            }
            _currentX = transform.position.x;
        }

        public void SnapToHero()
        {
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null)
            {
                _currentX = ClampCameraX(hero.transform.position.x + 1.4f);
                ApplyTransform();
            }
        }

        private void LateUpdate()
        {
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null)
            {
                float desiredX = ClampCameraX(hero.transform.position.x + hero.Facing * 1.15f);
                _currentX = Mathf.Lerp(_currentX, desiredX, 1f - Mathf.Exp(-7.5f * Time.deltaTime));
            }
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
