using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Hero high-velocity nail projectile fired by the Modified Nail Pistol.
    /// </summary>
    public sealed class HeroNailProjectile2D : MonoBehaviour
    {
        public float damage = 16f;
        public float poiseDamage = 7f;
        public int dir = 1;
        public float speed = 19f;
        public bool pinsTarget = true;

        private float _life = 0.65f;

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += Vector3.right * (dir * speed * dt);

            foreach (var enemy in EnemyActor2D.ActiveEnemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                Vector3 ec = enemy.transform.position + Vector3.up * 0.95f;
                if (Mathf.Abs(transform.position.x - ec.x) < 0.65f &&
                    Mathf.Abs(transform.position.y - ec.y) < 1.05f)
                {
                    enemy.TakeHit(damage, poiseDamage, dir, false, pinsTarget);
                    AudioDirector.Instance?.Play(pinsTarget ? SfxId.NailPin : SfxId.HitFleshLight);
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}
