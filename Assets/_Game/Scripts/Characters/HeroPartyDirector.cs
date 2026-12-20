using System;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Core ZZZ-style Single-Hero-On-Field Party & Combat Director:
    /// - Strictly ONE active hero on screen at all times (Luo Xiang or Xia Weisong).
    /// - Shared weapon pool (starts EMPTY; unlocked exclusively via world pickups; single HUD slot).
    /// - Distinct Luo vs Xia combo attacks, tag-in strikes, Gold Parry Assist, Red Dodge Bullet-Time Assist,
    ///   and Dazed Chain Finishers.
    /// - Xia Weisong's tag-in AND chain attacks both clear nearby enemy projectiles!
    /// </summary>
    public sealed class HeroPartyDirector : MonoBehaviour
    {
        public static HeroPartyDirector Instance { get; private set; }

        public HeroController2D luoHero;
        public HeroController2D xiaHero;

        [Header("Weapon Sprites")]
        public Sprite hammerSprite;
        public Sprite wrenchSprite;
        public Sprite pistolSprite;
        public Sprite nailProjSprite;

        public HeroId ActiveHeroId { get; private set; } = HeroId.Luo;
        public HeroController2D ActiveHero => ActiveHeroId == HeroId.Luo ? luoHero : xiaHero;
        public HeroController2D StandbyHero => ActiveHeroId == HeroId.Luo ? xiaHero : luoHero;

        public float LuoHp { get; private set; } = 140f;
        public float LuoMaxHp => 140f;
        public float XiaHp { get; private set; } = 110f;
        public float XiaMaxHp => 110f;

        public float ActiveHp => ActiveHeroId == HeroId.Luo ? LuoHp : XiaHp;
        public float ActiveMaxHp => ActiveHeroId == HeroId.Luo ? LuoMaxHp : XiaMaxHp;

        public WeaponId CurrentWeapon { get; private set; } = WeaponId.None;
        public readonly List<WeaponId> UnlockedWeapons = new List<WeaponId>();

        public int AssistPoints { get; private set; } = CombatTuning.StartAssistPoints;
        public float SwapCooldownRemaining { get; private set; }
        public float SwapCooldownRatio => Mathf.Clamp01(SwapCooldownRemaining / CombatTuning.SwapCooldown);

        public float ChainWindowRemaining { get; private set; }
        public EnemyActor2D ChainTarget { get; private set; }
        public bool IsChainReady => ChainWindowRemaining > 0f && ChainTarget != null && !ChainTarget.IsDead;

        public int NailAmmo { get; private set; } = CombatTuning.NailPistolMaxAmmo;
        public int ComboHits { get; private set; }
        public int TotalParries { get; private set; }
        public int TotalChains { get; private set; }
        public int TotalProjectilesCleared { get; private set; }

        public event Action<string, Color> OnCombatCallout;
        public event Action<WeaponId> OnWeaponUnlocked;
        public event Action OnBothHeroesDown;

        private int _comboStep;
        private float _comboResetTimer;
        private float _attackCooldown;
        private float _invulnTimer;
        private float _comboCounterDecay;
        private float _nailReloadTimer;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (luoHero != null) luoHero.OnMeteorSlamLanded += HandleMeteorSlamImpact;
            SyncFromSave();
            ActivateSingleHero(HeroId.Luo, luoHero != null ? luoHero.transform.position : Vector3.zero, 1);
        }

        public void SyncFromSave()
        {
            UnlockedWeapons.Clear();
            UnlockedWeapons.AddRange(SaveService.GetUnlockedWeapons());
            WeaponId savedEq = (WeaponId)SaveService.Data.equippedWeaponId;
            CurrentWeapon = UnlockedWeapons.Contains(savedEq) ? savedEq : WeaponId.None;
            RefreshHeldWeaponVisuals();
        }

        public void ResetForNewRun(Vector3 spawnPos)
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            AssistPoints = CombatTuning.StartAssistPoints;
            SwapCooldownRemaining = 0f;
            ChainWindowRemaining = 0f;
            ChainTarget = null;
            ComboHits = 0;
            NailAmmo = CombatTuning.NailPistolMaxAmmo;
            UnlockedWeapons.Clear();
            CurrentWeapon = WeaponId.None;
            ActivateSingleHero(HeroId.Luo, spawnPos, 1);
            RefreshHeldWeaponVisuals();
        }

        public void RespawnAtCheckpoint(Vector3 checkpointPos)
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            _invulnTimer = 1.0f;
            ActivateSingleHero(HeroId.Luo, checkpointPos, 1);
        }

        public void ArmChainWindow(EnemyActor2D dazedEnemy)
        {
            if (dazedEnemy == null || dazedEnemy.IsDead) return;
            ChainTarget = dazedEnemy;
            ChainWindowRemaining = CombatTuning.ChainWindowDuration;
            NotifyCallout(Loc.Get("call_chain_prompt"), new Color(1f, 0.85f, 0.25f));
        }

        public void GrantInvulnerability(float seconds)
        {
            _invulnTimer = Mathf.Max(_invulnTimer, seconds);
        }

        public void NotifyCallout(string text, Color color)
        {
            OnCombatCallout?.Invoke(text, color);
        }

        private void Update()
        {
            var input = InputIntentSource.Instance;
            float dt = Time.deltaTime;

            if (SwapCooldownRemaining > 0f) SwapCooldownRemaining = Mathf.Max(0f, SwapCooldownRemaining - dt);
            if (ChainWindowRemaining > 0f) ChainWindowRemaining = Mathf.Max(0f, ChainWindowRemaining - dt);
            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }
            if (_comboCounterDecay > 0f)
            {
                _comboCounterDecay -= dt;
                if (_comboCounterDecay <= 0f) ComboHits = 0;
            }

            // Passive nail ammo regen out of combat
            if (NailAmmo < CombatTuning.NailPistolMaxAmmo && _comboCounterDecay <= 0f)
            {
                _nailReloadTimer += dt;
                if (_nailReloadTimer >= 0.65f)
                {
                    _nailReloadTimer = 0f;
                    NailAmmo++;
                }
            }

            if (ActiveHero == null || (GameFeelDirector.Instance != null && GameFeelDirector.Instance.IsPaused))
                return;

            ActiveHero.TickActiveHero(input, dt);

            if (input == null || !input.ControlsEnabled) return;

            if (input.CycleWeaponPressed)
                CycleUnlockedWeapon();

            if (input.SwapPressed)
                TryExecuteSwap();

            if (input.AttackPressed && !ActiveHero.IsSlamDiving && _attackCooldown <= 0f)
                PerformComboAttack();
        }

        public void UnlockAndEquipWeapon(WeaponId id)
        {
            if (id == WeaponId.None) return;
            SaveService.UnlockWeapon(id);
            if (!UnlockedWeapons.Contains(id))
                UnlockedWeapons.Add(id);
            CurrentWeapon = id;
            RefreshHeldWeaponVisuals();
            AudioDirector.Instance?.Play(SfxId.WeaponUnlock);
            NotifyCallout(Loc.Get("unlock_prefix") + Loc.WeaponName(id), new Color(1f, 0.86f, 0.30f));
            OnWeaponUnlocked?.Invoke(id);
        }

        public void CycleUnlockedWeapon()
        {
            if (UnlockedWeapons.Count == 0) return;
            if (UnlockedWeapons.Count == 1)
            {
                CurrentWeapon = UnlockedWeapons[0];
            }
            else
            {
                int idx = UnlockedWeapons.IndexOf(CurrentWeapon);
                CurrentWeapon = UnlockedWeapons[(idx + 1) % UnlockedWeapons.Count];
            }
            SaveService.SetEquippedWeapon(CurrentWeapon);
            RefreshHeldWeaponVisuals();
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
        }

        private void RefreshHeldWeaponVisuals()
        {
            Sprite spr = CurrentWeapon switch
            {
                WeaponId.Hammer => hammerSprite,
                WeaponId.Wrench => wrenchSprite,
                WeaponId.NailPistol => pistolSprite,
                _ => null
            };
            float sc = CurrentWeapon == WeaponId.Hammer ? 0.72f : 0.60f;
            luoHero?.anim?.SetWeaponSprite(spr, sc);
            xiaHero?.anim?.SetWeaponSprite(spr, sc * 0.92f);
        }

        private void ActivateSingleHero(HeroId nextId, Vector3 pos, int facing)
        {
            ActiveHeroId = nextId;
            var active = ActiveHero;
            var standby = StandbyHero;

            if (standby != null)
                standby.gameObject.SetActive(false);

            if (active != null)
            {
                active.transform.position = pos;
                active.gameObject.SetActive(true);
                active.anim?.SetFacing(facing);
            }
            RefreshHeldWeaponVisuals();
        }

        public SwapActionKind TryExecuteSwap()
        {
            var standbyId = ActiveHeroId == HeroId.Luo ? HeroId.Xia : HeroId.Luo;
            float standbyHp = standbyId == HeroId.Luo ? LuoHp : XiaHp;
            if (standbyHp <= 0f || ActiveHero == null) return SwapActionKind.None;

            Vector3 pos = ActiveHero.transform.position;
            int facing = ActiveHero.Facing;

            // 1. Check Gold Parry Assist window first!
            EnemyActor2D goldAttacker = FindNearestEnemyInWindow(pos, 3.6f, goldParry: true);
            if (goldAttacker != null && AssistPoints > 0)
            {
                AssistPoints--;
                TotalParries++;
                SwapCooldownRemaining = CombatTuning.SwapCooldown * 0.5f;
                int dir = goldAttacker.transform.position.x >= pos.x ? 1 : -1;
                Vector3 clashPos = goldAttacker.transform.position + new Vector3(-dir * 1.15f, 0f, 0f);
                clashPos.y = pos.y;

                ActivateSingleHero(standbyId, clashPos, dir);
                GrantInvulnerability(0.45f);
                ActiveHero.anim?.PlayAttackPose(0.32f, 70f, -45f);
                goldAttacker.OnParriedByHero(dir);

                AudioDirector.Instance?.Play(SfxId.ParryClang, 0.03f);
                GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
                GameFeelDirector.Instance?.TriggerShake(0.28f, 0.22f);
                GameFeelDirector.Instance?.SpawnShockwaveRing(clashPos + Vector3.up * 1.0f, new Color(1f, 0.86f, 0.20f, 1f), 2.9f, 0.26f);
                ExecuteSwapEntryEffects(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_parry"), new Color(1f, 0.88f, 0.24f));
                return SwapActionKind.GoldParryAssist;
            }

            // 2. Check Red Unblockable Dodge-Swap Bullet-Time Assist!
            EnemyActor2D redAttacker = FindNearestEnemyInWindow(pos, 3.8f, goldParry: false);
            if (redAttacker != null)
            {
                SwapCooldownRemaining = CombatTuning.SwapCooldown * 0.6f;
                int dir = redAttacker.transform.position.x >= pos.x ? 1 : -1;
                ActivateSingleHero(standbyId, pos + Vector3.right * (-dir * 0.65f), dir);
                GrantInvulnerability(CombatTuning.RedDodgeInvuln);
                GameFeelDirector.Instance?.TriggerBulletTime(CombatTuning.RedBulletTimeDuration);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                ExecuteSwapEntryEffects(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_dodge"), new Color(1f, 0.36f, 0.36f));
                return SwapActionKind.RedDodgeAssist;
            }

            // 3. Check Dazed Enemy Chain Finisher (bypasses swap cooldown, restores +1 Assist Point!)
            if (IsChainReady)
            {
                var target = ChainTarget;
                ChainWindowRemaining = 0f;
                ChainTarget = null;
                TotalChains++;
                AssistPoints = Mathf.Min(CombatTuning.MaxAssistPoints, AssistPoints + 1);
                SwapCooldownRemaining = 0.65f;

                int dir = target.transform.position.x >= pos.x ? 1 : -1;
                Vector3 strikePos = target.transform.position + new Vector3(-dir * 1.2f, 0f, 0f);
                strikePos.y = pos.y;

                ActivateSingleHero(standbyId, strikePos, dir);
                GrantInvulnerability(0.45f);
                ExecuteSwapEntryEffects(standbyId, isChain: true);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
                GameFeelDirector.Instance?.TriggerShake(0.25f, 0.22f);
                NotifyCallout(Loc.Get("call_chain"), new Color(1f, 0.78f, 0.22f));
                return SwapActionKind.ChainFinisher;
            }

            // 4. Normal Tag-In Swap
            if (SwapCooldownRemaining > 0f) return SwapActionKind.None;

            SwapCooldownRemaining = CombatTuning.SwapCooldown;
            ActivateSingleHero(standbyId, pos, facing);
            GrantInvulnerability(CombatTuning.TagInInvuln);
            AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
            ExecuteSwapEntryEffects(standbyId, isChain: false);
            return SwapActionKind.NormalTag;
        }

        private void ExecuteSwapEntryEffects(HeroId heroId, bool isChain)
        {
            if (ActiveHero == null) return;
            var profile = CombatCatalog.GetProfile(heroId, CurrentWeapon);
            int dir = ActiveHero.Facing;
            Vector3 center = ActiveHero.transform.position;

            // Unified rule: Xia Weisong clears airborne enemy projectiles on BOTH normal tag-in AND chain!
            if (heroId == HeroId.Xia)
            {
                int cleared = CombatTokenPool.ClearEnemyProjectilesNear(center + Vector3.up * 0.9f, 3.6f);
                TotalProjectilesCleared += cleared;
                ActiveHero.ApplyImpulse(new Vector2(dir * 9.5f, 0.5f));
            }

            ActiveHero.anim?.PlayAttackPose(0.28f, 65f, -45f);
            float dmg = isChain ? profile.ChainDamage : profile.TagInDamage;
            float poise = isChain ? profile.ChainPoise : profile.TagInPoise;
            float radius = isChain ? 2.8f : 2.3f;

            GameFeelDirector.Instance?.SpawnSlashArc(center + new Vector3(dir * 0.95f, 1.0f, 0f), dir, profile.SlashColor, isChain ? 2.0f : 1.55f);
            if (heroId == HeroId.Luo || isChain)
                GameFeelDirector.Instance?.SpawnShockwaveRing(center + Vector3.up * 0.25f, profile.SlashColor, radius, 0.24f);

            DealAreaDamage(center + Vector3.right * (dir * 0.9f), radius, dmg, poise, dir, heroId == HeroId.Luo || profile.BreaksShieldFast);
        }

        private void PerformComboAttack()
        {
            var profile = CombatCatalog.GetProfile(ActiveHeroId, CurrentWeapon);
            int steps = profile.ComboDamage.Length;
            int step = _comboStep % steps;
            int dir = ActiveHero.Facing;

            _attackCooldown = profile.ComboCooldown[step];
            _comboResetTimer = 0.95f;
            _comboStep = (step + 1) % steps;

            bool finisher = step == steps - 1;
            ActiveHero.anim?.PlayAttackPose(_attackCooldown * 0.85f, finisher ? 80f : 50f, finisher ? -55f : -30f);

            if (ActiveHeroId == HeroId.Xia && !ActiveHero.IsGrounded)
                ActiveHero.TriggerAirHang(0.26f);

            // Ranged Nail Pistol handling
            if (profile.IsRanged)
            {
                if (NailAmmo > 0)
                {
                    NailAmmo--;
                    SpawnNailShot(dir, profile.ComboDamage[step], profile.ComboPoise[step] * CombatTuning.GunPoiseEfficiency, ActiveHeroId == HeroId.Xia || finisher);
                    AudioDirector.Instance?.Play(SfxId.NailFire);
                    if (ActiveHeroId == HeroId.Luo && finisher)
                    {
                        // Luo's 3rd shot fires a double heavy burst!
                        SpawnNailShot(dir, profile.ComboDamage[step] * 0.7f, 8f, true, 0.22f);
                    }
                    return;
                }
                // Out of ammo -> automatic pistol-whip melee strike!
            }

            AudioDirector.Instance?.Play(ActiveHeroId == HeroId.Luo ? SfxId.SwingHeavy : SfxId.SwingLight);
            ActiveHero.ApplyImpulse(new Vector2(dir * (finisher ? 4.2f : 2.0f), ActiveHero.IsGrounded ? 0f : 0.4f));

            Vector3 strikeOrigin = ActiveHero.transform.position + new Vector3(dir * (profile.Reach * 0.58f), 0.95f, 0f);
            GameFeelDirector.Instance?.SpawnSlashArc(strikeOrigin, dir, profile.SlashColor, finisher ? 1.75f : 1.35f, step % 2 == 0 ? -12f : 16f);

            bool breaksShield = (ActiveHeroId == HeroId.Luo && finisher) || profile.BreaksShieldFast;
            int landed = DealAreaDamage(strikeOrigin, profile.Reach * 0.72f, profile.ComboDamage[step], profile.ComboPoise[step], dir, breaksShield);

            // Melee hits feed +1 Nail Pistol round
            if (landed > 0 && NailAmmo < CombatTuning.NailPistolMaxAmmo)
                NailAmmo++;

            // Also smash nearby breakable crates!
            BreakableProp2D.HitPropsNear(strikeOrigin, profile.Reach * 0.8f);
        }

        private void SpawnNailShot(int dir, float dmg, float poise, bool pins, float yOffset = 0f)
        {
            var go = new GameObject("HeroNailShot");
            go.transform.position = ActiveHero.transform.position + new Vector3(dir * 0.75f, 1.02f + yOffset, 0f);
            go.transform.localScale = new Vector3(dir * 0.85f, 0.85f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = nailProjSprite != null ? nailProjSprite : Texture2DSpriteCache.WhiteSquare;
            sr.sortingOrder = SortingOrder.Projectiles;
            var nail = go.AddComponent<HeroNailProjectile2D>();
            nail.dir = dir;
            nail.damage = dmg;
            nail.poiseDamage = poise;
            nail.pinsTarget = pins;
        }

        private void HandleMeteorSlamImpact(HeroController2D hero, Vector3 impactPos)
        {
            AudioDirector.Instance?.Play(SfxId.HitFleshHeavy);
            GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopHeavy);
            GameFeelDirector.Instance?.TriggerShake(0.26f, 0.22f);
            GameFeelDirector.Instance?.SpawnShockwaveRing(impactPos + Vector3.up * 0.15f, new Color(1f, 0.74f, 0.20f, 0.96f), 3.1f, 0.28f);
            DealAreaDamage(impactPos + Vector3.up * 0.6f, 2.55f, 36f, 48f, hero.Facing, breaksShield: true);
            BreakableProp2D.HitPropsNear(impactPos, 2.5f);
            NotifyCallout(Loc.Get("call_slam"), new Color(1f, 0.76f, 0.22f));
        }

        private int DealAreaDamage(Vector3 center, float radius, float dmg, float poise, int dir, bool breaksShield)
        {
            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector3 ec = enemy.transform.position + Vector3.up * 0.95f;
                if (Vector2.Distance(center, ec) <= radius)
                {
                    enemy.TakeHit(dmg, poise, dir, breaksShield);
                    hits++;
                }
            }

            if (hits > 0)
            {
                ComboHits += hits;
                _comboCounterDecay = 2.8f;
                AudioDirector.Instance?.Play(breaksShield ? SfxId.HitFleshHeavy : SfxId.HitFleshLight);
                GameFeelDirector.Instance?.TriggerHitstop(breaksShield ? CombatTuning.HitstopHeavy : CombatTuning.HitstopLight);
                GameFeelDirector.Instance?.TriggerShake(breaksShield ? 0.16f : 0.08f, 0.12f);
            }
            return hits;
        }

        private static EnemyActor2D FindNearestEnemyInWindow(Vector3 origin, float maxDist, bool goldParry)
        {
            EnemyActor2D best = null;
            float bestDist = maxDist;
            foreach (var e in EnemyActor2D.ActiveEnemies)
            {
                if (e == null || e.IsDead) continue;
                bool match = goldParry ? e.InGoldParryWindow : e.InRedDodgeWindow;
                if (!match) continue;
                float d = Vector2.Distance(origin, e.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }
            return best;
        }

        public void ApplyHeroDamage(float amount, int hitDir, bool unblockable)
        {
            if (ActiveHero == null) return;
            if (_invulnTimer > 0f) return;

            _invulnTimer = 0.55f;
            if (ActiveHeroId == HeroId.Luo)
                LuoHp = Mathf.Max(0f, LuoHp - amount);
            else
                XiaHp = Mathf.Max(0f, XiaHp - amount);

            ActiveHero.anim?.PlayHurtPose(0.26f);
            ActiveHero.ApplyImpulse(new Vector2(hitDir * 4.2f, 2.2f));
            AudioDirector.Instance?.Play(SfxId.HeroHurt);
            GameFeelDirector.Instance?.TriggerShake(0.18f, 0.16f);

            if (ActiveHp <= 0f)
            {
                var otherId = ActiveHeroId == HeroId.Luo ? HeroId.Xia : HeroId.Luo;
                float otherHp = otherId == HeroId.Luo ? LuoHp : XiaHp;
                if (otherHp > 0f)
                {
                    // Auto emergency swap to surviving partner!
                    ActivateSingleHero(otherId, ActiveHero.transform.position, ActiveHero.Facing);
                    GrantInvulnerability(0.8f);
                    AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                }
                else
                {
                    OnBothHeroesDown?.Invoke();
                }
            }
        }

        public void HealBothHeroes(float amount)
        {
            if (LuoHp > 0f) LuoHp = Mathf.Min(LuoMaxHp, LuoHp + amount);
            if (XiaHp > 0f) XiaHp = Mathf.Min(XiaMaxHp, XiaHp + amount);
        }
    }
}
