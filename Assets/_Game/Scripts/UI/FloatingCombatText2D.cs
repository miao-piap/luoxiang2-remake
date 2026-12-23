using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Luo2.UI
{
    /// <summary>
    /// Crisp screen-space Canvas pooled floating combat text ("格挡!", "破盾!", "弹反!", damage pops).
    /// Renders directly on AdaptiveGameCanvas so text is razor-sharp at 1080p/2400x1080.
    /// </summary>
    public sealed class FloatingCombatText2D : MonoBehaviour
    {
        public static FloatingCombatText2D Instance { get; private set; }

        public RectTransform containerRect;
        public Font font;

        private sealed class ActivePop
        {
            public Text text;
            public RectTransform rt;
            public Vector3 worldPos;
            public float elapsed;
            public float duration;
            public float riseSpeed;
            public float driftX;
            public Color baseColor;
        }

        // v51: retained labels capped at 32 (overflow labels are destroyed
        // on return, same policy as GameObjectPool); ActivePop records are
        // pooled too so a damage pop allocates nothing in steady state.
        private const int MaxRetainedLabels = 32;
        private readonly List<ActivePop> _active = new List<ActivePop>();
        private readonly Queue<Text> _pool = new Queue<Text>();
        private readonly Queue<ActivePop> _popPool = new Queue<ActivePop>();
        private Canvas _canvas;

        private void Awake()
        {
            Instance = this;
            _canvas = GetComponentInParent<Canvas>();
            if (containerRect == null) containerRect = GetComponent<RectTransform>();
            Luo2.Core.GameplayUiEvents.OnFloatingText += SpawnInternal;
        }

        private void OnDestroy()
        {
            Luo2.Core.GameplayUiEvents.OnFloatingText -= SpawnInternal;
            if (Instance == this) Instance = null;
        }

        public static void Spawn(Vector3 worldPos, string label, Color color, int fontSize = 26, float duration = 0.65f)
        {
            if (Instance != null)
                Instance.SpawnInternal(worldPos, label, color, fontSize, duration);
        }

        private void SpawnInternal(Vector3 worldPos, string label, Color color, int fontSize, float duration)
        {
            if (containerRect == null || Camera.main == null) return;

            Text txt = _pool.Count > 0 ? _pool.Dequeue() : CreateLabel();
            txt.text = label;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.gameObject.SetActive(true);

            Vector3 jitter = new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(0f, 0.18f), 0f);
            var pop = _popPool.Count > 0 ? _popPool.Dequeue() : new ActivePop();
            pop.text = txt;
            pop.rt = txt.rectTransform;
            pop.worldPos = worldPos + jitter;
            pop.elapsed = 0f;
            pop.duration = duration;
            pop.riseSpeed = fontSize >= 32 ? 1.85f : (fontSize >= 28 ? 1.45f : 1.15f);
            pop.driftX = Random.Range(-0.55f, 0.55f);
            pop.baseColor = color;
            PositionPop(pop);
            _active.Add(pop);
        }

        private Text CreateLabel()
        {
            var go = new GameObject("CombatPop", typeof(RectTransform));
            go.transform.SetParent(containerRect, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 52f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var txt = go.AddComponent<Text>();
            txt.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            var grad = go.AddComponent<HoyoTextStyle>();
            grad.topColor = Color.white;
            grad.bottomColor = new Color(0.94f, 0.80f, 0.54f, 1f);
            grad.perGlyphGradient = true;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.06f, 0.12f, 0.90f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);
            return txt;
        }

        private void PositionPop(ActivePop pop)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(pop.worldPos);
            Camera uiCam = (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? _canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(containerRect, screen, uiCam, out Vector2 localPt))
                pop.rt.anchoredPosition = localPt;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.elapsed += dt;
                float t = Mathf.Clamp01(p.elapsed / Mathf.Max(0.05f, p.duration));
                p.worldPos += new Vector3(p.driftX * (1f - t) * dt, p.riseSpeed * (1f - 0.35f * t) * dt, 0f);
                PositionPop(p);

                float scale = t < 0.22f
                    ? Mathf.LerpUnclamped(0.55f, 1.15f, Luo2.Core.Ease.OutBack(t / 0.22f))
                    : Mathf.Lerp(1.15f, 1.0f, (t - 0.22f) / 0.25f);
                p.rt.localScale = new Vector3(scale, scale, 1f);
                Color c = p.baseColor;
                c.a = p.baseColor.a * (1f - t * t);
                p.text.color = c;

                if (p.elapsed >= p.duration)
                {
                    p.text.gameObject.SetActive(false);
                    if (_pool.Count < MaxRetainedLabels)
                        _pool.Enqueue(p.text);
                    else
                        Destroy(p.text.gameObject);
                    p.text = null;
                    p.rt = null;
                    if (_popPool.Count < MaxRetainedLabels)
                        _popPool.Enqueue(p);
                    _active.RemoveAt(i);
                }
            }
        }
    }
}
