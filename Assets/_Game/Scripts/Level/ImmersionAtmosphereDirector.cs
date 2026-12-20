using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Adds atmospheric dusk depth & visceral low-HP feedback:
    /// - Persistent radial dusk screen vignette (pulses softly crimson below 30% HP).
    /// - 28 lightweight drifting evening dust / warm ember motes across the camera frustum.
    /// </summary>
    public sealed class ImmersionAtmosphereDirector : MonoBehaviour
    {
        public Image vignetteOverlay;
        public Sprite moteSprite;
        public Material moteMaterial;
        public int moteCount = 28;

        private struct Mote
        {
            public Transform tf;
            public SpriteRenderer sr;
            public Vector2 offsetFromCam;
            public Vector2 vel;
            public float phase;
            public float baseAlpha;
        }

        private Mote[] _motes;

        private void Start()
        {
            if (moteSprite == null) return;
            _motes = new Mote[moteCount];
            var root = new GameObject("DuskDustMotes").transform;
            root.SetParent(transform, false);

            for (int i = 0; i < moteCount; i++)
            {
                var go = new GameObject($"Mote_{i}");
                go.transform.SetParent(root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = moteSprite;
                if (moteMaterial != null) sr.sharedMaterial = moteMaterial;
                sr.sortingOrder = SortingOrder.CombatVfx + 6;
                float sz = Random.Range(0.08f, 0.16f);
                go.transform.localScale = new Vector3(sz, sz, 1f);
                float a = Random.Range(0.14f, 0.32f);
                sr.color = i % 3 == 0
                    ? new Color(1f, 0.72f, 0.34f, a)
                    : new Color(1f, 0.90f, 0.68f, a);

                _motes[i] = new Mote
                {
                    tf = go.transform,
                    sr = sr,
                    offsetFromCam = new Vector2(Random.Range(-11f, 11f), Random.Range(-4.5f, 5.2f)),
                    vel = new Vector2(Random.Range(-0.55f, -0.18f), Random.Range(0.12f, 0.42f)),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    baseAlpha = a
                };
            }
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            float dt = Time.unscaledDeltaTime;

            if (_motes != null && cam != null)
            {
                Vector3 cp = cam.transform.position;
                for (int i = 0; i < _motes.Length; i++)
                {
                    var m = _motes[i];
                    if (m.tf == null) continue;
                    m.offsetFromCam += m.vel * dt;
                    m.offsetFromCam.x += Mathf.Sin(Time.unscaledTime * 1.4f + m.phase) * 0.08f * dt;
                    if (m.offsetFromCam.x < -11.5f) m.offsetFromCam.x = 11.5f;
                    if (m.offsetFromCam.y > 5.5f) m.offsetFromCam.y = -4.5f;
                    m.tf.position = new Vector3(cp.x + m.offsetFromCam.x, cp.y + m.offsetFromCam.y, 0f);
                    Color c = m.sr.color;
                    c.a = m.baseAlpha * (0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 2.2f + m.phase));
                    m.sr.color = c;
                    _motes[i] = m;
                }
            }

            if (vignetteOverlay != null && HeroPartyDirector.Instance != null)
            {
                var p = HeroPartyDirector.Instance;
                float hpFrac = p.ActiveMaxHp > 0f ? p.ActiveHp / p.ActiveMaxHp : 1f;
                if (hpFrac < 0.30f)
                {
                    float pulse = 0.50f + 0.28f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    vignetteOverlay.color = new Color(0.75f, 0.12f, 0.12f, pulse);
                }
                else
                {
                    vignetteOverlay.color = new Color(1f, 1f, 1f, 0.65f);
                }
            }
        }
    }
}
