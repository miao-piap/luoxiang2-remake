using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Thrown enemy projectile (e.g. Express Rider's thermal meal box).
    /// </summary>
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        public float damage = 11f;
        public Vector2 velocity;
        public float gravity = 8.5f;
        public float floorY = -3.2f;

        private float _life = 4.0f;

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
            GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position, new Color(0.4f, 0.95f, 1f, 0.9f), 0.9f, 0.16f);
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

            velocity.y -= gravity * dt;
            transform.position += (Vector3)(velocity * dt);
            transform.Rotate(0f, 0f, -360f * dt * Mathf.Sign(velocity.x));

            if (transform.position.y <= floorY)
            {
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position, new Color(1f, 0.78f, 0.25f, 0.65f), 0.8f, 0.15f);
                Destroy(gameObject);
                return;
            }

            var party = HeroPartyDirector.Instance;
            if (party != null && party.ActiveHero != null)
            {
                Vector3 heroCenter = party.ActiveHero.transform.position + Vector3.up * 0.9f;
                if (Vector2.Distance(transform.position, heroCenter) <= 0.72f)
                {
                    party.ApplyHeroDamage(damage, velocity.x >= 0f ? 1 : -1, false);
                    Destroy(gameObject);
                }
            }
        }
    }
}
