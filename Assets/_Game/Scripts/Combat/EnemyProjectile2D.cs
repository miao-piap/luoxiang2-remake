using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Thrown enemy projectile (e.g. Wu Shurui's hellfire orb or arc-lobbed projectile).
    /// </summary>
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        public float damage = 11f;
        public Vector2 velocity;
        public float gravity = 8.5f;
        public float floorY = -3.2f;
        public float laneY = -3.25f;
        public float altitude = 1.15f;
        public bool isArcLob;

        private float _life = 4.0f;
        private float _emberTimer;

        private void Start()
        {
            if (isArcLob) return;
            var feel = GameFeelDirector.Instance;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && feel != null && feel.additiveVfxMaterial != null)
                sr.sharedMaterial = feel.additiveVfxMaterial;

            var tr = gameObject.AddComponent<TrailRenderer>();
            tr.time = 0.22f;
            tr.minVertexDistance = 0.08f;
            tr.widthCurve = Luo2.Core.Ease.SpindleTrailCurve(0.34f);
            tr.sortingOrder = SortingOrder.Projectiles - 1;
            tr.material = (feel != null && feel.additiveVfxMaterial != null)
                ? feel.additiveVfxMaterial
                : new Material(Shader.Find("Sprites/Default"));
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.62f, 0.84f), 0f), new GradientColorKey(new Color(0.95f, 0.12f, 0.48f), 1f) },
                new[] { new GradientAlphaKey(0.88f, 0f), new GradientAlphaKey(0.0f, 1f) });
            tr.colorGradient = grad;
        }

        private void OnEnable()
        {
            if (!CombatTokenPool.ActiveEnemyProjectiles.Contains(this))
                CombatTokenPool.ActiveEnemyProjectiles.Add(this);
        }

        private void OnDestroy()
        {
            CombatTokenPool.ActiveEnemyProjectiles.Remove(this);
        }

        public void DeflectDestroy()
        {
            GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position, new Color(0.4f, 0.95f, 1f, 0.85f), 0.9f, 0.16f);
            Destroy(gameObject);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (isArcLob)
            {
                // 2.5D lobbed meal box: moves linearly toward target laneY while visual altitude arcs under gravity!
                float x = transform.position.x + velocity.x * dt;
                velocity.y -= gravity * dt;
                altitude += velocity.y * dt;
                transform.position = new Vector3(x, laneY + Mathf.Max(0f, altitude), 0f);
                transform.Rotate(0f, 0f, -360f * dt * Mathf.Sign(velocity.x));

                if (altitude <= 0f)
                {
                    GameFeelDirector.Instance?.EmitDustPuff(new Vector3(x, laneY, 0f), 4, new Color(0.95f, 0.56f, 0.28f, 0.7f));
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                // Flat 2.5D directional projectile (Hellfire orbs traveling across Y-lanes!)
                Vector3 pos = transform.position + (Vector3)(velocity * dt);
                laneY = pos.y - 1.15f;
                transform.position = pos;
                transform.Rotate(0f, 0f, -220f * dt * Mathf.Sign(velocity.x));
                _emberTimer -= dt;
                if (_emberTimer <= 0f)
                {
                    _emberTimer = 0.065f;
                    GameFeelDirector.Instance?.EmitFlameEmbers(pos, new Color(1f, 0.24f, 0.62f, 0.85f), 2);
                }
            }

            var party = HeroPartyDirector.Instance;
            if (party != null && party.ActiveHero != null)
            {
                float heroX = party.ActiveHero.transform.position.x;
                float heroY = party.ActiveHero.transform.position.y;
                float heroAlt = party.ActiveHero.Altitude;
                if (isArcLob)
                {
                    if (Mathf.Abs(transform.position.x - heroX) <= 0.72f &&
                        Mathf.Abs(laneY - heroY) <= 0.52f &&
                        altitude <= heroAlt + 1.6f)
                    {
                        party.ApplyHeroDamage(damage, velocity.x >= 0f ? 1 : -1, false);
                        GameFeelDirector.Instance?.SpawnHitImpact(transform.position, velocity.x >= 0f ? 1 : -1, new Color(1f, 0.28f, 0.60f), isHeavy: true);
                        Destroy(gameObject);
                    }
                }
                else
                {
                    if (Mathf.Abs(transform.position.x - heroX) <= 0.72f &&
                        Mathf.Abs(transform.position.y - (heroY + heroAlt + 1.05f)) <= 0.78f)
                    {
                        party.ApplyHeroDamage(damage, velocity.x >= 0f ? 1 : -1, false);
                        GameFeelDirector.Instance?.SpawnHitImpact(transform.position, velocity.x >= 0f ? 1 : -1, new Color(1f, 0.28f, 0.60f), isHeavy: true);
                        Destroy(gameObject);
                    }
                }
            }
        }
    }
}
