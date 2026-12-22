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
    public sealed class StreetGroundHazard2D : MonoBehaviour
    {
        public GroundZoneKind kind;
        public float duration = 4.0f;
        public float radiusX = 1.05f;
        public float radiusY = 0.50f;
        public float damage = 4f;
        public SpriteRenderer sr;
        public Sprite[] flipbookFrames;

        private float _elapsed;
        private float _tickTimer;
        private bool _erupted;
        private Vector3 _baseScale;

        public static StreetGroundHazard2D Spawn(GroundZoneKind kind, Vector3 groundPos, Sprite sprite,
            float duration, float radiusX, float radiusY, float damage, Color color, Material mat = null, Sprite[] flipbookFrames = null)
        {
            var go = new GameObject($"GroundZone_{kind}");
            go.transform.position = new Vector3(groundPos.x, Mathf.Clamp(groundPos.y, StreetBounds.LaneMinY, StreetBounds.LaneMaxY), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = SortingOrder.GroundDecals + 2;
            if (mat != null) sr.sharedMaterial = mat;

            float sx = radiusX * 0.42f;
            float sy = radiusY * 0.85f;
            go.transform.localScale = new Vector3(sx, sy, 1f);

            var hz = go.AddComponent<StreetGroundHazard2D>();
            hz.kind = kind;
            hz.duration = duration;
            hz.radiusX = radiusX;
            hz.radiusY = radiusY;
            hz.damage = damage;
            hz.sr = sr;
            hz.flipbookFrames = flipbookFrames;
            hz._baseScale = go.transform.localScale;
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
                    if (flipbookFrames != null && flipbookFrames.Length > 0)
                    {
                        int fi = Mathf.Clamp(Mathf.FloorToInt(t * flipbookFrames.Length), 0, flipbookFrames.Length - 1);
                        if (flipbookFrames[fi] != null) sr.sprite = flipbookFrames[fi];
                    }
                    transform.rotation = Quaternion.Euler(0f, 0f, _elapsed * 24f);
                }

                if (!_erupted && _elapsed >= duration)
                {
                    _erupted = true;
                    GameFeelDirector.Instance?.EmitFlameEmbers(transform.position + Vector3.up * 0.35f, new Color(1f, 0.24f, 0.56f, 1f), 14);
                    GameFeelDirector.Instance?.EmitRockDebris(transform.position + Vector3.up * 0.18f, 8);
                    GameFeelDirector.Instance?.SpawnHitImpact(transform.position + Vector3.up * 0.55f, 1, new Color(1f, 0.24f, 0.56f), isHeavy: true, isCrit: true);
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
