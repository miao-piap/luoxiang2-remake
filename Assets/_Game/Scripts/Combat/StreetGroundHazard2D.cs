using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    public enum GroundZoneKind
    {
        ChiliOilPuddle = 0,     // Dropped by Delivery meal boxes -> slows hero & gentle burn ticks!
        BossHellfireCircle = 1, // Wu Shurui P2 delayed floor rune -> step off lane before eruption!
        RhythmAuraPulse = 2     // Square-Dance Auntie decorative expanding buff wave!
    }

    /// <summary>
    /// V11 2.5D ground-lane combat hazards & tactical area telegraphs.
    /// Forces players to actively shift up/down along the XY street lanes!
    /// </summary>
    public sealed class StreetGroundHazard2D : MonoBehaviour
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

        public static StreetGroundHazard2D Spawn(GroundZoneKind kind, Vector3 groundPos, Sprite sprite,
            float duration, float radiusX, float radiusY, float damage, Color color, Material mat = null)
        {
            var go = new GameObject($"GroundZone_{kind}");
            go.transform.position = new Vector3(groundPos.x, Mathf.Clamp(groundPos.y, StreetBounds.LaneMinY, StreetBounds.LaneMaxY), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = SortingOrder.GroundDecals + 2;
            if (mat != null) sr.sharedMaterial = mat;

            float sx = kind == GroundZoneKind.ChiliOilPuddle ? radiusX * 0.90f : radiusX * 0.42f;
            float sy = kind == GroundZoneKind.ChiliOilPuddle ? radiusY * 1.45f : radiusY * 0.85f;
            go.transform.localScale = new Vector3(sx, sy, 1f);

            var hz = go.AddComponent<StreetGroundHazard2D>();
            hz.kind = kind;
            hz.duration = duration;
            hz.radiusX = radiusX;
            hz.radiusY = radiusY;
            hz.damage = damage;
            hz.sr = sr;
            hz._baseScale = go.transform.localScale;
            return hz;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;
            var party = HeroPartyDirector.Instance;
            var hero = party != null ? party.ActiveHero : null;

            if (kind == GroundZoneKind.RhythmAuraPulse)
            {
                float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.1f, duration));
                transform.localScale = _baseScale * Mathf.Lerp(0.35f, 1.85f, t);
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = (1f - t) * 0.85f;
                    sr.color = c;
                }
                if (_elapsed >= duration) Destroy(gameObject);
                return;
            }

            if (kind == GroundZoneKind.ChiliOilPuddle)
            {
                if (hero != null && hero.IsGrounded)
                {
                    float dx = Mathf.Abs(hero.transform.position.x - transform.position.x);
                    float dy = Mathf.Abs(hero.transform.position.y - transform.position.y);
                    if (dx <= radiusX && dy <= radiusY)
                    {
                        hero.ApplySlow(0.35f);
                        _tickTimer -= dt;
                        if (_tickTimer <= 0f)
                        {
                            _tickTimer = 0.85f;
                            party.ApplyHeroDamage(damage, hero.Facing * -1, unblockable: false);
                        }
                    }
                }
                if (sr != null && _elapsed > duration - 0.8f)
                {
                    Color c = sr.color;
                    c.a = Mathf.Clamp01((duration - _elapsed) / 0.8f) * 0.88f;
                    sr.color = c;
                }
                if (_elapsed >= duration) Destroy(gameObject);
                return;
            }

            if (kind == GroundZoneKind.BossHellfireCircle)
            {
                float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.1f, duration));
                float pulse = 1.0f + 0.08f * Mathf.Sin(_elapsed * 18f);
                transform.localScale = _baseScale * pulse;
                if (sr != null)
                {
                    Color c = Color.Lerp(new Color(1f, 0.35f, 0.55f, 0.72f), new Color(1f, 0.85f, 0.35f, 0.98f), t);
                    sr.color = c;
                }

                if (!_erupted && _elapsed >= duration)
                {
                    _erupted = true;
                    GameFeelDirector.Instance?.EmitFlameEmbers(transform.position + Vector3.up * 0.35f, new Color(1f, 0.24f, 0.56f, 1f), 14);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position, new Color(1f, 0.32f, 0.55f, 0.85f), 2.4f, 0.24f, flatGround: true);
                    GameFeelDirector.Instance?.TriggerShake(0.22f, 0.18f);
                    AudioDirector.Instance?.Play(SfxId.ShieldBreak, 0.15f);

                    if (hero != null && hero.IsGrounded)
                    {
                        float dx = Mathf.Abs(hero.transform.position.x - transform.position.x);
                        float dy = Mathf.Abs(hero.transform.position.y - transform.position.y);
                        if (dx <= radiusX && dy <= radiusY)
                            party.ApplyHeroDamage(damage, hero.Facing * -1, unblockable: true);
                    }
                    Destroy(gameObject);
                }
            }
        }
    }
}
