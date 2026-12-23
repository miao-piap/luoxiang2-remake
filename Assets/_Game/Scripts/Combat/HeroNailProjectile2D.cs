using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Hero high-velocity nail projectile fired by the Modified Nail Pistol:
    /// - Xia fires piercing long-range nails that pass through up to 2 targets and embed nails for detonation!
    /// - Luo fires high-impact buckshot nails in a close-range shotgun cone!
    /// </summary>
    public sealed class HeroNailProjectile2D : PooledBehaviour
    {
        public Sprite nailSprite;
        public float damage = 16f;
        public float poiseDamage = 7f;
        public Vector2 velocity = new Vector2(19f, 0f);
        public bool pinsTarget = true;
        public int pierceRemaining = 1;

        private float _life = 0.62f;
        private bool _energyGranted;
        private readonly System.Collections.Generic.HashSet<EnemyActor2D> _hitSet =
            new System.Collections.Generic.HashSet<EnemyActor2D>();

        public override void ResetForPoolReuse()
        {
            nailSprite = null;
            damage = 16f;
            poiseDamage = 7f;
            velocity = new Vector2(19f, 0f);
            pinsTarget = true;
            pierceRemaining = 1;
            _life = 0.62f;
            _energyGranted = false;
            _hitSet.Clear();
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

            transform.position += (Vector3)(velocity * dt);
            int dir = velocity.x >= 0f ? 1 : -1;

            // Also trigger street hazards with gunfire!
            StreetHazard2D.TriggerHazardsNear(transform.position, 0.75f, dir);

            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead || _hitSet.Contains(enemy)) continue;
                Vector3 ec = enemy.transform.position + Vector3.up * (enemy.Altitude + 1.0f);
                if (Mathf.Abs(transform.position.x - ec.x) < 0.72f &&
                    Mathf.Abs(transform.position.y - ec.y) < 0.95f)
                {
                    _hitSet.Add(enemy);
                    if (!_energyGranted)
                    {
                        _energyGranted = true;
                        HeroPartyDirector.Instance?.GrantCombatEnergy(0f, 5f, 4f);
                    }
                    enemy.EmbedNail(dir, nailSprite);
                    enemy.TakeHit(damage, poiseDamage, dir, breaksShield: false, pinBriefly: pinsTarget);
                    AudioDirector.Instance?.Play(pinsTarget ? SfxId.NailPin : SfxId.HitFleshLight);

                    pierceRemaining--;
                    if (pierceRemaining <= 0)
                    {
                        ReturnToPool();
                        return;
                    }
                }
            }
        }
    }
}
