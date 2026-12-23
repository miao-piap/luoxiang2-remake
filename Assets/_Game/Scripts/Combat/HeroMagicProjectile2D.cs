using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// V28 Directional Hero Projectile for Xia Weisong · Wind Blades (+25% team Wind Amp)
    /// and Zhuo Jiabin · Ninja Kunai (non-stacking Bleed).
    /// </summary>
    public sealed class HeroMagicProjectile2D : PooledBehaviour
    {
        public Vector2 velocity;
        public float damage = 20f;
        public float poiseDamage = 14f;
        public float shieldDamage = 6f;
        public float maxDistance = 9.0f;
        public int pierceRemaining = 1;
        public bool applyWindAmp;
        public bool applyBleed;
        public Color tintColor = Color.white;
        public Color impactColor = Color.cyan;
        public float spinDegPerSec;

        private Vector3 _startPos;
        private EnemyActor2D _lastHitEnemy;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        public override void ResetForPoolReuse()
        {
            velocity = Vector2.zero;
            damage = 20f;
            poiseDamage = 14f;
            shieldDamage = 6f;
            maxDistance = 9.0f;
            pierceRemaining = 1;
            applyWindAmp = false;
            applyBleed = false;
            tintColor = Color.white;
            impactColor = Color.cyan;
            spinDegPerSec = 0f;
            _startPos = Vector3.zero;
            _lastHitEnemy = null;
            transform.rotation = Quaternion.identity;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) { _sr.color = Color.white; _sr.flipX = false; _sr.flipY = false; }
        }

        // Called by the spawner after transform/fields are written, just
        // before activation. Replaces the old Start() capture, which only
        // ran once per instance and would go stale on pooled reuse.
        public void Begin()
        {
            _startPos = transform.position;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _sr.color = tintColor;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            transform.position += (Vector3)(velocity * dt);
            if (Mathf.Abs(spinDegPerSec) > 0.1f)
                transform.Rotate(0f, 0f, spinDegPerSec * dt);

            if (Vector3.Distance(_startPos, transform.position) >= maxDistance)
            {
                ReturnToPool();
                return;
            }

            Vector3 p = transform.position;
            int hitDir = velocity.x >= 0f ? 1 : -1;


            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                if (enemy == _lastHitEnemy) continue;

                float dx = Mathf.Abs(enemy.transform.position.x - p.x);
                float dy = Mathf.Abs(enemy.transform.position.y - (p.y - 0.85f));
                if (dx <= 0.95f && dy <= StreetBounds.LaneDepthHitTolerance + 0.18f)
                {
                    _lastHitEnemy = enemy;
                    var form = applyWindAmp ? CharacterFormId.XiaWind : CharacterFormId.ZhuoNinja;
                    bool finisher = !applyWindAmp; // kunai fan is Zhuo's 3rd-stage finisher
                    // Xia wind pushes (3.4), Zhuo kunai stays light (2.2).
                    enemy.ApplyLaunchAndHit(damage, poiseDamage, new Vector2(hitDir * (applyWindAmp ? 3.4f : 2.2f), 0.35f),
                        breaksShield: false, startBowling: false, canDetonateNails: false,
                        shieldDamage: shieldDamage, addsStunStack: false,
                        applyWindAmp: applyWindAmp, applyBleed: applyBleed, hitColor: impactColor);
                    AudioDirector.Instance?.Play(applyWindAmp ? SfxId.WindCast : SfxId.HitFleshLight,
                        GameFeelDirector.NormalHitPitchOffset(form, finisher), p.x);
                    GameFeelDirector.Instance?.PlayNormalHitFeedback(form, finisher);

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
