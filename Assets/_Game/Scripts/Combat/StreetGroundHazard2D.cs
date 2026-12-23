using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    public enum GroundZoneKind
    {
        BossHellfireCircle = 0 // Wu Shurui P2 delayed floor rune -> step off lane before eruption!
    }

    /// <summary>
    /// V11 2.5D ground-lane combat hazards & tactical area telegraphs.
    /// Forces players to actively shift up/down along the XY street lanes!
    /// </summary>
    public sealed class StreetGroundHazard2D : PooledBehaviour
    {
        public GroundZoneKind kind;
        public float duration = 4.0f;
        public float radiusX = 1.05f;
        public float radiusY = 0.50f;
        public float damage = 4f;
        public SpriteRenderer sr;

        private float _elapsed;
        private float _tickTimer;
        private bool _erupted;
        private Vector3 _baseScale;

        private static readonly List<StreetGroundHazard2D> ActiveZones =
            new List<StreetGroundHazard2D>();

        private static readonly GameObjectPool<StreetGroundHazard2D> Pool =
            new GameObjectPool<StreetGroundHazard2D>(CreatePooled);

        public static void ClearAllActive()
        {
            for (int i = ActiveZones.Count - 1; i >= 0; i--)
            {
                var z = ActiveZones[i];
                if (z != null) z.ReturnToPool();
                else ActiveZones.RemoveAt(i);
            }
        }

        private void OnEnable()
        {
            if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
        }

        private void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        private static StreetGroundHazard2D CreatePooled()
        {
            var go = new GameObject("GroundZone");
            go.SetActive(false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = SortingOrder.GroundDecals + 2;
            var hz = go.AddComponent<StreetGroundHazard2D>();
            hz.sr = sr;
            return hz;
        }

        public override void ResetForPoolReuse()
        {
            kind = GroundZoneKind.BossHellfireCircle;
            duration = 4.0f;
            radiusX = 1.05f;
            radiusY = 0.50f;
            damage = 4f;
            _elapsed = 0f;
            _tickTimer = 0f;
            _erupted = false;
            _baseScale = Vector3.one;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr != null) { sr.color = Color.white; sr.flipX = false; sr.flipY = false; }
        }

        public static StreetGroundHazard2D Spawn(GroundZoneKind kind, Vector3 groundPos, Sprite sprite,
            float duration, float radiusX, float radiusY, float damage, Color color)
        {
            var hz = Pool.Get();
            var go = hz.gameObject;
            go.name = $"GroundZone_{kind}";
            go.transform.position = new Vector3(groundPos.x, Mathf.Clamp(groundPos.y, StreetBounds.LaneMinY, StreetBounds.LaneMaxY), 0f);
            hz.sr.sprite = sprite;
            hz.sr.color = color;
            hz.sr.sortingOrder = SortingOrder.GroundDecals + 2;

            float sx = radiusX * 0.42f;
            float sy = radiusY * 0.85f;
            go.transform.localScale = new Vector3(sx, sy, 1f);

            hz.kind = kind;
            hz.duration = duration;
            hz.radiusX = radiusX;
            hz.radiusY = radiusY;
            hz.damage = damage;
            hz._baseScale = go.transform.localScale;
            go.SetActive(true);
            return hz;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;
            var party = HeroPartyDirector.Instance;
            var hero = party != null ? party.ActiveHero : null;

            if (kind == GroundZoneKind.BossHellfireCircle)
            {
                float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.1f, duration));
                float pulse = 1.0f + 0.08f * Mathf.Sin(_elapsed * 18f);
                transform.localScale = _baseScale * pulse;
                if (sr != null)
                {
                    Color c = Color.Lerp(new Color(1f, 0.35f, 0.55f, 0.72f), new Color(1f, 0.85f, 0.35f, 0.98f), t);
                    sr.color = c;
                    transform.rotation = Quaternion.Euler(0f, 0f, _elapsed * 24f);
                }

                if (!_erupted && _elapsed >= duration)
                {
                    _erupted = true;
                    GameFeelDirector.Instance?.TriggerShake(0.22f, 0.18f);
                    AudioDirector.Instance?.Play(SfxId.ShieldBreak, 0.15f);

                    if (hero != null && hero.IsGrounded)
                    {
                        float dx = Mathf.Abs(hero.transform.position.x - transform.position.x);
                        float dy = Mathf.Abs(hero.transform.position.y - transform.position.y);
                        if (dx <= radiusX && dy <= radiusY)
                            party.ApplyHeroDamage(damage, hero.Facing * -1, unblockable: true);
                    }
                    ReturnToPool();
                }
            }
        }
    }
}
