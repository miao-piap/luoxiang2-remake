using System;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Hero projectile spawning, split out of HeroPartyDirector (v51).
    /// Owns the shuriken and magic blade/kunai pools and the Zhuo
    /// shuriken recast-window state. (The shoulder-cannon rune-bolt
    /// and nail-pistol pools were removed with those cancelled
    /// systems in v54.) Speeds/damages/timings unchanged.
    /// </summary>
    public sealed class HeroProjectileSpawner
    {
        private readonly Func<Sprite> _shurikenProjSprite;

        private readonly GameObjectPool<ZhuoShuriken2D> _shurikenPool =
            new GameObjectPool<ZhuoShuriken2D>(() => CreatePooled<ZhuoShuriken2D>("ZhuoShuriken"));
        private readonly GameObjectPool<HeroMagicProjectile2D> _magicPool =
            new GameObjectPool<HeroMagicProjectile2D>(() => CreatePooled<HeroMagicProjectile2D>("HeroMagicProj"));

        private static T CreatePooled<T>(string name) where T : PooledBehaviour
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.AddComponent<SpriteRenderer>();
            return go.AddComponent<T>();
        }

        public HeroProjectileSpawner(Func<Sprite> shurikenProjSprite)
        {
            _shurikenProjSprite = shurikenProjSprite;
        }

        // ---- Zhuo shuriken: throw, recast window, blink ----

        private ZhuoShuriken2D _activeZhuoShuriken;
        private float _zhuoRecastLockTimer;

        public bool IsZhuoShurikenActive => _activeZhuoShuriken != null;
        // Zhuo stage-2 (blink recast) window: opens on stage-1 throw, lasts 3s.
        // Cooldown only starts after stage 2 is cast OR the window expires.
        public const float ZhuoRecastWindowDuration = 3.0f;
        public float ZhuoRecastWindowRemaining { get; private set; }
        public float ZhuoRecastWindowRatio => Mathf.Clamp01(ZhuoRecastWindowRemaining / ZhuoRecastWindowDuration);
        public bool IsZhuoRecastWindowOpen => _activeZhuoShuriken != null && ZhuoRecastWindowRemaining > 0f;

        /// <summary>Advance recast timers. Returns true on the frame the
        /// window expires unused (caller starts the skill cooldown).</summary>
        public bool TickZhuoRecast(float dt, float unscaledDt)
        {
            if (_zhuoRecastLockTimer > 0f) _zhuoRecastLockTimer = Mathf.Max(0f, _zhuoRecastLockTimer - unscaledDt);
            if (ZhuoRecastWindowRemaining > 0f)
            {
                ZhuoRecastWindowRemaining = Mathf.Max(0f, ZhuoRecastWindowRemaining - dt);
                if (ZhuoRecastWindowRemaining <= 0f && _activeZhuoShuriken != null)
                {
                    // Window expired without stage 2: shuriken fades, cooldown starts now.
                    var sh = _activeZhuoShuriken;
                    _activeZhuoShuriken = null;
                    sh.ReturnToPool();
                    return true;
                }
            }
            return false;
        }

        /// <summary>Remove any active shuriken without starting cooldown
        /// (new run / save restore paths).</summary>
        public void ClearActiveShuriken()
        {
            if (_activeZhuoShuriken != null)
            {
                var sh = _activeZhuoShuriken;
                _activeZhuoShuriken = null;
                sh.ReturnToPool();
            }
            ZhuoRecastWindowRemaining = 0f;
            _zhuoRecastLockTimer = 0f;
        }

        public bool TryCastOrRecastZhuoSkill(HeroPartyDirector party)
        {
            if (!party.ZhuoUnlocked || party.ActiveFormId != CharacterFormId.ZhuoNinja || party.zhuoHero == null) return false;

            // Stage 2: Second [E] press blinks Zhuo directly to the spinning shuriken!
            if (_activeZhuoShuriken != null)
            {
                if (_zhuoRecastLockTimer > 0f) return false;
                var sh = _activeZhuoShuriken;
                _activeZhuoShuriken = null;
                ZhuoRecastWindowRemaining = 0f;
                party.ZhuoSkillCooldownRemaining = HeroPartyDirector.ZhuoSkillCooldownDuration;
                sh.TriggerTeleportRecast(party.zhuoHero, out int pathHits, out int aoeHits);
                party.RegisterLandedHitsInternal(pathHits + aoeHits, heavyFeel: true);
                party.RaiseZhuoSkillCast();
                return true;
            }

            // Stage 1: Throw spinning giant shuriken forward applying Bleed
            if (party.ZhuoSkillCooldownRemaining > 0f || party.IsSkillCastRoutineRunning) return false;
            party.CancelActiveAttackInternal();
            int dir = party.zhuoHero.Facing;
            party.zhuoHero.anim?.PlaySkillClip(0.36f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.ShurikenThrow, 0f, party.zhuoHero.transform.position.x);

            var shur = _shurikenPool.Get();
            var go = shur.gameObject;
            go.transform.position = party.zhuoHero.transform.position + new Vector3(dir * 0.9f, 0.88f, 0f);
            go.transform.localScale = Vector3.one * 0.0762f; // v29: shuriken content diameter 0.38u (499px @100PPU), body brightened steel
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = _shurikenProjSprite() != null ? _shurikenProjSprite() : Texture2DSpriteCache.WhiteSquare;
            sr.sortingOrder = SortingOrder.Projectiles + 2;

            shur.direction = dir;
            shur.onReturned = returned =>
            {
                if (_activeZhuoShuriken == returned) _activeZhuoShuriken = null;
            };
            _activeZhuoShuriken = shur;
            _zhuoRecastLockTimer = 0.14f;
            ZhuoRecastWindowRemaining = ZhuoRecastWindowDuration;
            shur.Begin();
            go.SetActive(true);
            AudioDirector.Instance?.PlayBattleVoice("voice_zhuo_skill", 3);
            party.RaiseZhuoSkillCast();
            return true;
        }

        // ---- Xia wind blade / Zhuo kunai ----

        public void SpawnHeroMagicProj(HeroController2D actor, Sprite spr, float speed, float spreadDeg,
            float damage, float shieldDmg, float maxDist, int pierce, Color tint, Color impactCol,
            bool applyWindAmp, bool applyBleed, float scale = 0.65f, float spin = 0f)
        {
            if (actor == null) return;
            int dir = actor.Facing;
            var proj = _magicPool.Get();
            var go = proj.gameObject;
            go.name = applyWindAmp ? "XiaWindBlade" : "ZhuoKunai";
            go.transform.position = actor.transform.position + new Vector3(dir * 0.82f, 1.05f, 0f);
            go.transform.localScale = new Vector3(dir * scale, scale, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, spreadDeg * dir);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = spr != null ? spr : Texture2DSpriteCache.WhiteSquare;
            sr.sortingOrder = SortingOrder.Projectiles + 1;

            float rad = spreadDeg * Mathf.Deg2Rad;
            proj.velocity = new Vector2(dir * Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed);
            proj.damage = damage;
            proj.shieldDamage = shieldDmg;
            proj.maxDistance = maxDist;
            proj.pierceRemaining = pierce;
            proj.tintColor = tint;
            proj.impactColor = impactCol;
            proj.applyWindAmp = applyWindAmp;
            proj.applyBleed = applyBleed;
            proj.spinDegPerSec = spin;
            proj.Begin();
            go.SetActive(true);
        }

    }
}
