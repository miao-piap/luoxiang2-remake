using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// V28 Directional Hero Projectile for Xia Weisong · Wind Blades (+25% team Wind Amp)
    /// and Zhuo Jiabin · Ninja Kunai (non-stacking Bleed).
    /// </summary>
    public sealed class HeroMagicProjectile2D : MonoBehaviour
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
        private float _sparkTimer;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            _startPos = transform.position;
            if (_sr != null) _sr.color = tintColor;

            var feel = GameFeelDirector.Instance;
            if (applyWindAmp && _sr != null && feel != null)
                _sr.sharedMaterial = feel.energyScrollVfxMaterial != null ? feel.energyScrollVfxMaterial : feel.additiveVfxMaterial;

            var tr = gameObject.AddComponent<TrailRenderer>();
            tr.time = 0.16f;
            tr.minVertexDistance = 0.08f;
            tr.widthCurve = Luo2.Core.Ease.SpindleTrailCurve(applyWindAmp ? 0.22f : 0.14f);
            tr.sortingOrder = SortingOrder.Projectiles;
            tr.material = (feel != null && feel.additiveVfxMaterial != null)
                ? feel.additiveVfxMaterial
                : new Material(Shader.Find("Sprites/Default"));
            Color head = applyWindAmp ? new Color(0.76f, 1.0f, 0.94f) : new Color(1f, 0.62f, 0.68f);
            Color tail = applyWindAmp ? new Color(0.18f, 0.92f, 0.72f) : new Color(1f, 0.14f, 0.24f);
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) },
                new[] { new GradientAlphaKey(0.84f, 0f), new GradientAlphaKey(0.0f, 1f) });
            tr.colorGradient = grad;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            transform.position += (Vector3)(velocity * dt);
            if (Mathf.Abs(spinDegPerSec) > 0.1f)
                transform.Rotate(0f, 0f, spinDegPerSec * dt);

            if (Vector3.Distance(_startPos, transform.position) >= maxDistance)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 p = transform.position;
            int hitDir = velocity.x >= 0f ? 1 : -1;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.06f;
                GameFeelDirector.Instance?.EmitDirectionalSparks(p, -hitDir, impactColor, 2);
            }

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
                        applyWindAmp: applyWindAmp, applyBleed: applyBleed, hitColor: impactColor,
                        hitParticles: GameFeelDirector.NormalHitParticles(form, finisher));
                    AudioDirector.Instance?.Play(applyWindAmp ? SfxId.WindCast : SfxId.HitFleshLight,
                        GameFeelDirector.NormalHitPitchOffset(form, finisher), p.x);
                    GameFeelDirector.Instance?.PlayNormalHitFeedback(form, finisher);

                    pierceRemaining--;
                    if (pierceRemaining <= 0)
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
            }
        }
    }
}
