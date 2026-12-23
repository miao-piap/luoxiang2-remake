using System;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// v51: hero projectile spawning, split out of HeroPartyDirector.
    /// Owns the four hero projectile pools (rune bolt / shuriken / magic
    /// blade+kunai / nail) and the Zhuo shuriken recast-window state.
    /// HeroPartyDirector keeps party/skill state and delegates here;
    /// sprite references are injected as providers so builder-assigned
    /// fields on the director are read at spawn time, as before.
    /// All speeds/damages/timings are the pre-split values, unchanged.
    /// </summary>
    public sealed class HeroProjectileSpawner
    {
        private readonly Func<Sprite> _runeBoltSprite;
        private readonly Func<Sprite> _nailProjSprite;
        private readonly Func<Sprite> _shurikenProjSprite;

        private readonly GameObjectPool<DwarfRuneBolt2D> _runeBoltPool =
            new GameObjectPool<DwarfRuneBolt2D>(() => CreatePooled<DwarfRuneBolt2D>("DwarfRuneBolt"));
        private readonly GameObjectPool<ZhuoShuriken2D> _shurikenPool =
            new GameObjectPool<ZhuoShuriken2D>(() => CreatePooled<ZhuoShuriken2D>("ZhuoShuriken"));
        private readonly GameObjectPool<HeroMagicProjectile2D> _magicPool =
            new GameObjectPool<HeroMagicProjectile2D>(() => CreatePooled<HeroMagicProjectile2D>("HeroMagicProj"));
        private readonly GameObjectPool<HeroNailProjectile2D> _nailPool =
            new GameObjectPool<HeroNailProjectile2D>(() => CreatePooled<HeroNailProjectile2D>("HeroNailShot"));

        private static T CreatePooled<T>(string name) where T : PooledBehaviour
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.AddComponent<SpriteRenderer>();
            return go.AddComponent<T>();
        }

        public HeroProjectileSpawner(Func<Sprite> runeBoltSprite, Func<Sprite> nailProjSprite,
            Func<Sprite> shurikenProjSprite)
        {
            _runeBoltSprite = runeBoltSprite;
            _nailProjSprite = nailProjSprite;
            _shurikenProjSprite = shurikenProjSprite;
        }

        // ---- Xia shoulder-cannon rune bolts ----

        public void FireDwarfShoulderCannonVolley(HeroController2D xiaHero, int count = 2)
        {
            if (xiaHero == null || !xiaHero.gameObject.activeInHierarchy) return;
            xiaHero.anim?.TriggerShoulderCannonRecoil();
            int dir = xiaHero.Facing;
            Vector3 muzzle = xiaHero.transform.position + new Vector3(dir * 0.45f, 1.55f, 0f);

            for (int i = 0; i < count; i++)
            {
                var bolt = _runeBoltPool.Get();
                var go = bolt.gameObject;
                go.transform.position = muzzle + new Vector3(0f, i * 0.16f, 0f);
                go.transform.localScale = Vector3.one * 0.65f;
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = _runeBoltSprite() != null ? _runeBoltSprite() : Texture2DSpriteCache.WhiteSquare;
                sr.sortingOrder = SortingOrder.Projectiles + 1;
                float spreadY = (i - (count - 1) * 0.5f) * 3.5f;
                bolt.velocity = new Vector2(dir * 16.5f, 2.2f + spreadY);
                go.SetActive(true);
            }
            AudioDirector.Instance?.Play(SfxId.NailFire, 0.18f);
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

        // ---- Nail pistol shots ----

        public void SpawnNailProjectile(HeroController2D actor, int dir, float spreadDeg, float speed, float dmg, float poise, bool pins, int pierce)
        {
            var nail = _nailPool.Get();
            var go = nail.gameObject;
            go.transform.position = actor.transform.position + new Vector3(dir * 0.82f, 1.15f, 0f);
            go.transform.localScale = new Vector3(dir * 0.85f, 0.85f, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, spreadDeg * dir);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = _nailProjSprite() != null ? _nailProjSprite() : Texture2DSpriteCache.WhiteSquare;
            sr.sortingOrder = SortingOrder.Projectiles;

            float rad = spreadDeg * Mathf.Deg2Rad;
            nail.nailSprite = _nailProjSprite();
            nail.velocity = new Vector2(dir * Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed);
            nail.damage = dmg;
            nail.poiseDamage = poise;
            nail.pinsTarget = pins;
            nail.pierceRemaining = pierce;
            go.SetActive(true);
        }
    }
}
