using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Thrown enemy projectile (e.g. Wu Shurui's hellfire orb or arc-lobbed projectile).
    /// </summary>
    public sealed class EnemyProjectile2D : PooledBehaviour
    {
        public float damage = 11f;
        public Vector2 velocity;
        public float gravity = 8.5f;
        public float floorY = -3.2f;
        public float laneY = -3.25f;
        public float altitude = 1.15f;
        public bool isArcLob;

        private float _life = 4.0f;

        // Shared pool for enemy projectiles (hellfire orbs). Static so it
        // survives across spawns; destroyed entries are pruned by the pool.
        public static readonly GameObjectPool<EnemyProjectile2D> Pool =
            new GameObjectPool<EnemyProjectile2D>(CreatePooled);

        private static EnemyProjectile2D CreatePooled()
        {
            var go = new GameObject("TieflingHellfireOrb");
            go.SetActive(false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = SortingOrder.Projectiles;
            return go.AddComponent<EnemyProjectile2D>();
        }

        public override void ResetForPoolReuse()
        {
            damage = 11f;
            velocity = Vector2.zero;
            gravity = 8.5f;
            floorY = -3.2f;
            laneY = -3.25f;
            altitude = 1.15f;
            isArcLob = false;
            _life = 4.0f;
            transform.rotation = Quaternion.identity;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) { sr.color = Color.white; sr.flipX = false; sr.flipY = false; }
        }

        private void OnEnable()
        {
            if (!CombatTokenPool.ActiveEnemyProjectiles.Contains(this))
                CombatTokenPool.ActiveEnemyProjectiles.Add(this);
        }

        private void OnDisable()
        {
            // Pooled reuse: an idle projectile must not stay deflectable.
            CombatTokenPool.ActiveEnemyProjectiles.Remove(this);
        }

        protected override void OnDestroy()
        {
            CombatTokenPool.ActiveEnemyProjectiles.Remove(this);
            base.OnDestroy();
        }

        public void DeflectDestroy()
        {
            ReturnToPool();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                ReturnToPool();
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
                    ReturnToPool();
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
                        ReturnToPool();
                    }
                }
                else
                {
                    if (Mathf.Abs(transform.position.x - heroX) <= 0.72f &&
                        Mathf.Abs(transform.position.y - (heroY + heroAlt + 1.05f)) <= 0.78f)
                    {
                        party.ApplyHeroDamage(damage, velocity.x >= 0f ? 1 : -1, false);
                        ReturnToPool();
                    }
                }
            }
        }
    }
}
