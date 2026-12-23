using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Homing Dwarven Arcane Rune Bolt automatically fired by Xia Weisong's Shoulder Cannon
    /// during Forge Overdrive whenever Xia attacks or dodges!
    /// </summary>
    public sealed class DwarfRuneBolt2D : PooledBehaviour
    {
        public float damage = 10f;
        public float poiseDamage = 8f;
        public float speed = 17.5f;
        public Vector2 velocity;

        private float _life = 1.1f;

        public override void ResetForPoolReuse()
        {
            damage = 10f;
            poiseDamage = 8f;
            speed = 17.5f;
            velocity = Vector2.zero;
            _life = 1.1f;
            transform.rotation = Quaternion.identity;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) { sr.color = Color.white; sr.flipX = false; sr.flipY = false; }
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

            // Gently home toward nearest living enemy!
            EnemyActor2D nearest = null;
            float bestDist = 11f;
            foreach (var e in EnemyActor2D.ActiveEnemies)
            {
                if (e == null || e.IsDead) continue;
                float d = Vector2.Distance(transform.position, e.transform.position + Vector3.up * 1.0f);
                if (d < bestDist)
                {
                    bestDist = d;
                    nearest = e;
                }
            }

            if (nearest != null)
            {
                Vector2 desired = ((Vector2)(nearest.transform.position + Vector3.up * 1.05f - transform.position)).normalized * speed;
                velocity = Vector2.Lerp(velocity, desired, 1f - Mathf.Exp(-9f * dt));
            }

            transform.position += (Vector3)(velocity * dt);
            if (velocity.sqrMagnitude > 0.1f)
            {
                float ang = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, ang);
            }

            int dir = velocity.x >= 0f ? 1 : -1;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector3 ec = enemy.transform.position + Vector3.up * (enemy.Altitude + 1.0f);
                if (Mathf.Abs(transform.position.x - ec.x) <= 0.78f && Mathf.Abs(transform.position.y - ec.y) <= 0.85f)
                {
                    enemy.TakeHit(damage, poiseDamage, dir, breaksShield: true, pinBriefly: false);
                    AudioDirector.Instance?.Play(SfxId.HitFleshLight, 0.12f);
                    ReturnToPool();
                    return;
                }
            }
        }
    }
}
