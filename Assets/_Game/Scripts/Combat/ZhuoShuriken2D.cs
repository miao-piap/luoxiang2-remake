using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// V28 Zhuo Jiabin · Ninja [E] 2-Stage Shuriken Blink:
    /// Stage 1: Throws a spinning giant shuriken forward applying damage + non-stacking Bleed.
    /// Stage 2: Pressing [E] again blinks Zhuo directly to the shuriken, slicing ALL enemies
    ///          along the path AND unleashing a wide landing AoE burst (all applying Bleed!).
    /// </summary>
    public sealed class ZhuoShuriken2D : MonoBehaviour
    {
        public int direction = 1;
        public float speed = 16.0f;
        public float maxTravelDist = 7.2f;
        public float hoverDuration = 3.5f;
        public float flightDamage = 36f;
        public float pathDamage = 52f;
        public float landingAoeDamage = 58f;
        public float landingAoeRadius = 3.2f;
        public float landingShieldDamage = 24f;

        public bool IsHovering { get; private set; }
        public float RemainingLife => _hoverTimer;

        private Vector3 _originPos;
        private float _traveled;
        private float _hoverTimer;
        private SpriteRenderer _sr;
        private readonly HashSet<EnemyActor2D> _flightHitEnemies = new HashSet<EnemyActor2D>();

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            _originPos = transform.position;
            _hoverTimer = hoverDuration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            transform.Rotate(0f, 0f, -720f * direction * dt);

            if (!IsHovering)
            {
                float step = speed * dt;
                Vector3 p = transform.position;
                float nextX = Mathf.Clamp(p.x + direction * step, 0.9f, StreetBounds.WorldLength - 0.9f);
                float moved = Mathf.Abs(nextX - p.x);
                p.x = nextX;
                transform.position = p;
                _traveled += moved;

                // Slice enemies touched along outgoing throw
                for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    var enemy = EnemyActor2D.ActiveEnemies[i];
                    if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                    if (_flightHitEnemies.Contains(enemy)) continue;

                    float dx = Mathf.Abs(enemy.transform.position.x - p.x);
                    float dy = Mathf.Abs(enemy.transform.position.y - (p.y - 0.85f));
                    if (dx <= 1.05f && dy <= StreetBounds.LaneWideHitTolerance)
                    {
                        _flightHitEnemies.Add(enemy);
                        enemy.ApplyLaunchAndHit(flightDamage, 22f, new Vector2(direction * 3.0f, 0.6f),
                            breaksShield: false, startBowling: false, canDetonateNails: false,
                            shieldDamage: 12f, addsStunStack: false, applyWindAmp: false, applyBleed: true);
                        GameFeelDirector.Instance?.SpawnHitImpact(p, direction, new Color(1f, 0.34f, 0.36f), isHeavy: false);
                    }
                }

                if (_traveled >= maxTravelDist || moved <= 0.001f)
                {
                    IsHovering = true;
                    GameFeelDirector.Instance?.SpawnShockwaveRing(p, new Color(1f, 0.34f, 0.36f, 0.78f), 1.45f, 0.20f);
                }
            }
            else
            {
                _hoverTimer -= dt;
                float pulse = 1.0f + 0.14f * Mathf.Sin(Time.time * 12f);
                transform.localScale = Vector3.one * (0.72f * pulse);
                if (_sr != null)
                    _sr.color = Color.Lerp(Color.white, new Color(1f, 0.56f, 0.42f), 0.5f + 0.5f * Mathf.Sin(Time.time * 14f));
                if (_hoverTimer <= 0f)
                {
                    Destroy(gameObject);
                }
            }
        }

        public int TriggerTeleportRecast(HeroController2D zhuo, out int pathHits, out int aoeHits)
        {
            pathHits = 0;
            aoeHits = 0;
            if (zhuo == null)
            {
                Destroy(gameObject);
                return 0;
            }

            Vector3 startPos = zhuo.transform.position;
            Vector3 targetPos = new Vector3(
                Mathf.Clamp(transform.position.x, 0.9f, StreetBounds.WorldLength - 0.9f),
                Mathf.Clamp(transform.position.y - 0.85f, StreetBounds.LaneMinY, StreetBounds.LaneMaxY),
                0f);

            float minX = Mathf.Min(startPos.x, targetPos.x) - 0.75f;
            float maxX = Mathf.Max(startPos.x, targetPos.x) + 0.75f;
            float midY = (startPos.y + targetPos.y) * 0.5f;
            int dir = targetPos.x >= startPos.x ? 1 : -1;

            // Leave ninja flash trail along blink corridor
            int trailPuffs = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(targetPos.x - startPos.x) / 1.1f), 2, 7);
            for (int t = 0; t <= trailPuffs; t++)
            {
                float u = t / (float)trailPuffs;
                Vector3 tp = Vector3.Lerp(startPos, targetPos, u) + Vector3.up * 0.85f;
                GameFeelDirector.Instance?.SpawnSlashArc(tp, dir, new Color(1f, 0.30f, 0.36f, 0.92f), 1.35f, 0f, isHeavy: true);
                GameFeelDirector.Instance?.EmitDustPuff(tp - Vector3.up * 0.5f, 2, new Color(0.86f, 0.24f, 0.30f, 0.65f));
            }

            // Teleport Zhuo instantly to the shuriken beacon!
            zhuo.TeleportTo(targetPos);
            zhuo.anim?.SetFacing(dir);
            zhuo.anim?.PlayAttackPose(0.32f, useSecondaryPose: true, 140f, -140f, AttackMotionStyle.Whirlwind360);
            AudioDirector.Instance?.Play(SfxId.SwapWhoosh, 0.20f);
            AudioDirector.Instance?.Play(SfxId.HitFleshHeavy, 0.08f);
            GameFeelDirector.Instance?.TriggerShake(0.28f, 0.22f);
            GameFeelDirector.Instance?.SpawnShockwaveRing(targetPos + Vector3.up * 0.2f,
                new Color(1f, 0.28f, 0.34f, 0.95f), landingAoeRadius * 1.45f, 0.32f, flatGround: true);

            // Track enemies hit by Path vs Landing AoE (both apply non-stacking Bleed!)
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                Vector3 ep = enemy.transform.position;
                if (ep.x >= minX && ep.x <= maxX && Mathf.Abs(ep.y - midY) <= StreetBounds.LaneWideHitTolerance + 0.35f)
                {
                    enemy.ApplyLaunchAndHit(pathDamage, 28f, new Vector2(dir * 3.8f, 0.9f),
                        breaksShield: false, startBowling: false, canDetonateNails: false,
                        shieldDamage: 14f, addsStunStack: false, applyWindAmp: false, applyBleed: true);
                    GameFeelDirector.Instance?.SpawnHitImpact(ep + Vector3.up * 0.9f, dir, new Color(1f, 0.22f, 0.28f), isHeavy: true);
                    pathHits++;
                }
            }

            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                Vector3 ep = enemy.transform.position;
                float dx = Mathf.Abs(ep.x - targetPos.x);
                float dy = Mathf.Abs(ep.y - targetPos.y);
                if (dx <= landingAoeRadius && dy <= StreetBounds.LaneWideHitTolerance + 0.25f)
                {
                    int outDir = ep.x >= targetPos.x ? 1 : -1;
                    enemy.ApplyLaunchAndHit(landingAoeDamage, 36f, new Vector2(outDir * 4.5f, 1.4f),
                        breaksShield: false, startBowling: false, canDetonateNails: false,
                        shieldDamage: landingShieldDamage, addsStunStack: false, applyWindAmp: false, applyBleed: true);
                    GameFeelDirector.Instance?.SpawnHitImpact(ep + Vector3.up * 0.9f, outDir, new Color(1f, 0.28f, 0.32f), isHeavy: true, isCrit: true);
                    aoeHits++;
                }
            }

            Destroy(gameObject);
            return pathHits + aoeHits;
        }
    }
}
