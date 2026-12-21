using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    public enum AttackPhase
    {
        None = 0,
        Startup = 1,
        Active = 2,
        Recovery = 3
    }

    /// <summary>
    /// V3 Dual-Protagonist Combat, Unique Character Traits & Ultimate Director:
    /// - Luo Xiang Unique Trait: RED-HOT RAGE GAUGE -> Erupts into Shirtless Berserk Form (12s, Super-Armor,
    ///   +55% ATK, weapon STRICTLY LOCKED to Bare Savage Fists!).
    /// - Xia Weisong Unique Trait: DWARVEN FORGE GAUGE -> Activates Forge Overdrive (12s, deploys Dwarven
    ///   Rune Shoulder Cannon auto-firing homing rune bolts on every swing/shot + 25% speed boost!).
    /// - Ultimate Skills ([U] / Touch ULT): Luo's Earthshatter Orc King Slam & Xia's Ten-Thousand Nails Volley!
    /// - Smart touchscreen melee auto-facing assist + ZZZ Dual-Relay Swap + Nail Detonation.
    /// </summary>
    public sealed class HeroPartyDirector : MonoBehaviour
    {
        public static HeroPartyDirector Instance { get; private set; }

        public HeroController2D luoHero;
        public HeroController2D xiaHero;

        [Header("Weapon & Trait Sprites")]
        public Sprite hammerSprite;
        public Sprite wrenchSprite;
        public Sprite pistolSprite;
        public Sprite nailProjSprite;
        public Sprite runeBoltSprite;

        public HeroId ActiveHeroId { get; private set; } = HeroId.Xia;
        public HeroController2D ActiveHero => ActiveHeroId == HeroId.Luo ? luoHero : xiaHero;
        public HeroController2D StandbyHero => ActiveHeroId == HeroId.Luo ? xiaHero : luoHero;

        public float LuoHp { get; private set; } = 220f;
        public float LuoMaxHp => 220f;
        public float XiaHp { get; private set; } = 180f;
        public float XiaMaxHp => 180f;

        public float ActiveHp => ActiveHeroId == HeroId.Luo ? LuoHp : XiaHp;
        public float ActiveMaxHp => ActiveHeroId == HeroId.Luo ? LuoMaxHp : XiaMaxHp;

        public WeaponId CurrentWeapon { get; private set; } = WeaponId.None;
        // Fixed innate loadouts in V15: Xia = bare fists (None), Luo = Octagon Hammer (Hammer)!
        public WeaponId EffectiveWeapon => ActiveHeroId == HeroId.Luo ? WeaponId.Hammer : WeaponId.None;
        public readonly List<WeaponId> UnlockedWeapons = new List<WeaponId>();

        // Unique Hero Trait Gauges & Active Transformation Timers
        public float LuoRageGauge { get; private set; }
        public bool IsLuoRedHot => _luoRedHotRemaining > 0f;
        public float LuoTraitRatio => IsLuoRedHot
            ? Mathf.Clamp01(_luoRedHotRemaining / CombatTuning.LuoRedHotDuration)
            : Mathf.Clamp01(LuoRageGauge / CombatTuning.MaxTraitGauge);

        public float XiaForgeGauge { get; private set; }
        public bool IsXiaOverdrive => _xiaOverdriveRemaining > 0f;
        public float XiaTraitRatio => IsXiaOverdrive
            ? Mathf.Clamp01(_xiaOverdriveRemaining / CombatTuning.XiaOverdriveDuration)
            : Mathf.Clamp01(XiaForgeGauge / CombatTuning.MaxTraitGauge);

        public float ActiveTraitRatio => ActiveHeroId == HeroId.Luo ? LuoTraitRatio : XiaTraitRatio;
        public bool IsActiveHeroTransformed => ActiveHeroId == HeroId.Luo ? IsLuoRedHot : IsXiaOverdrive;

        // Shared Ultimate Gauge (0..100)
        public float UltimateGauge { get; private set; }
        public float UltimateRatio => Mathf.Clamp01(UltimateGauge / CombatTuning.MaxUltimateGauge);
        // Ubisoft-Style Progressive Feature Unlocks (gradual reveal across Chapter 1!)
        public bool HeavyChargeUnlocked { get; private set; }
        public bool AttackAndDodgeUnlocked { get; private set; }
        public bool PartnerSwapUnlocked { get; private set; }
        public bool PotionUnlocked { get; private set; }
        public bool LuoSkillUnlocked { get; private set; }
        public const float LuoSkillCooldownDuration = 5.5f;
        public float LuoSkillCooldownRemaining { get; private set; }
        public float LuoSkillCooldownRatio => Mathf.Clamp01(LuoSkillCooldownRemaining / LuoSkillCooldownDuration);

        // V27 Magic Crystals, Shop & Xia Weisong Wind Magic
        public int MagicCrystals { get; private set; }
        public bool ShopUnlocked { get; private set; }
        public bool XiaWindUnlocked { get; private set; }
        public const float XiaSkillCooldownDuration = 4.5f;
        public float XiaSkillCooldownRemaining { get; private set; }
        public float XiaSkillCooldownRatio => Mathf.Clamp01(XiaSkillCooldownRemaining / XiaSkillCooldownDuration);
        public bool ActiveHeroHasSkillUnlocked =>
            (ActiveHeroId == HeroId.Luo && LuoSkillUnlocked) || (ActiveHeroId == HeroId.Xia && XiaWindUnlocked);
        public float ActiveHeroSkillCooldownRemaining =>
            ActiveHeroId == HeroId.Luo ? LuoSkillCooldownRemaining : XiaSkillCooldownRemaining;
        public float ActiveHeroSkillCooldownRatio =>
            ActiveHeroId == HeroId.Luo ? LuoSkillCooldownRatio : XiaSkillCooldownRatio;

        public bool IsCastingSkill => _skillCastRoutine != null;
        public int PotionCount { get; private set; } = 3;
        public const int StartPotions = 3;
        public int MaxPotions => 9;
        public bool ParryUnlocked { get; private set; }
        public bool TraitGaugeUnlocked { get; private set; }
        public bool UltimateUnlocked { get; private set; }

        public bool IsUltimateReady => false;

        public int AssistPoints { get; private set; } = CombatTuning.StartAssistPoints;
        public float SwapCooldownRemaining { get; private set; }
        public float DualRelayCooldownRemaining { get; private set; }
        public float SwapCooldownRatio => Mathf.Clamp01(SwapCooldownRemaining / 0.80f);

        public float ChainWindowRemaining { get; private set; }
        public EnemyActor2D ChainTarget { get; private set; }
        public bool IsChainReady => false;

        public bool IsGoldParryAvailableNearHero => false;

        public int NailAmmo { get; private set; } = CombatTuning.NailPistolMaxAmmo;
        public int ComboHits { get; private set; }
        public float StyleScore => 0f;
        public string StyleRank => "";

        public int TotalParries { get; private set; }
        public int TotalChains { get; private set; }
        public int TotalDualRelays { get; private set; }
        public int TotalSignatureMoves { get; private set; }
        public int TotalUltimatesUsed { get; private set; }
        public int TotalLuoRedHotBursts { get; private set; }
        public int TotalXiaOverdrives { get; private set; }
        public int TotalProjectilesCleared { get; private set; }

        public bool IsMidAttack => _midAttackWindowTimer > 0f || CurrentAttackPhase != AttackPhase.None;
        public AttackPhase CurrentAttackPhase { get; private set; } = AttackPhase.None;

        public event Action<string, Color> OnCombatCallout;
        public event Action<WeaponId> OnWeaponUnlocked;
        public event Action OnGuardBlockedLightHit;
        public event Action OnBothHeroesDown;
        public event Action OnPotionDrunk;
        public event Action OnLuoSkillCast;
        public event Action<int> OnCrystalsChanged;
        public event Action OnXiaWindPurchased;
        public event Action OnXiaSkillCast;

        public void NotifyGuardBlockedLightHit() => OnGuardBlockedLightHit?.Invoke();

        private int _comboStep;
        private int _hitsTowardAssist;
        private float _comboResetTimer;
        private float _comboCommitLock;
        private float _attackCooldown;
        private float _phaseTimer;
        private float _recoveryTotalDuration;
        private float _bufferedAttackTimer;
        private MoveStepSpec _pendingStep;
        private Color _pendingSlashColor;
        private bool _pendingIsSignature;
        private bool _pendingIsFinisher;
        private HeroId _pendingHeroId;
        private float _midAttackWindowTimer;
        private float _invulnTimer;
        private float _comboCounterDecay;
        private float _nailReloadTimer;
        private float _luoRedHotRemaining;
        private float _luoSteamVfxTimer;
        private float _xiaOverdriveRemaining;
        private Coroutine _relayGhostRoutine;
        private Coroutine _skillCastRoutine;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            if (!Application.isMobilePlatform)
                QualitySettings.vSyncCount = 1;
        }

        private void Start()
        {
            SyncFromSave();
            ActivateSingleHero(HeroId.Xia, xiaHero != null ? xiaHero.transform.position : Vector3.zero, 1, cancelRelayGhost: true);
        }

        public void SyncFromSave()
        {
            UnlockedWeapons.Clear();
            CurrentWeapon = WeaponId.None;
            RefreshHeldWeaponVisuals();
        }

        public void ResetForNewRun(Vector3 spawnPos)
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            AssistPoints = 0;
            _hitsTowardAssist = 0;
            SwapCooldownRemaining = 0f;
            DualRelayCooldownRemaining = 0f;
            ChainWindowRemaining = 0f;
            CancelActiveAttack();
            ChainTarget = null;
            ComboHits = 0;
            LuoRageGauge = 0f;
            XiaForgeGauge = 0f;
            UltimateGauge = 0f;
            HeavyChargeUnlocked = false;
            AttackAndDodgeUnlocked = false;
            PartnerSwapUnlocked = false;
            PotionUnlocked = false;
            LuoSkillUnlocked = false;
            LuoSkillCooldownRemaining = 0f;
            MagicCrystals = 0;
            ShopUnlocked = false;
            XiaWindUnlocked = false;
            XiaSkillCooldownRemaining = 0f;
            OnCrystalsChanged?.Invoke(0);
            if (_skillCastRoutine != null) { StopCoroutine(_skillCastRoutine); _skillCastRoutine = null; }
            PotionCount = StartPotions;
            ParryUnlocked = false;
            TraitGaugeUnlocked = false;
            UltimateUnlocked = false;
            EndLuoRedHot();
            EndXiaOverdrive();
            NailAmmo = CombatTuning.NailPistolMaxAmmo;
            UnlockedWeapons.Clear();
            CurrentWeapon = WeaponId.None;
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            ActivateSingleHero(HeroId.Xia, spawnPos, 1, cancelRelayGhost: true);
            RefreshHeldWeaponVisuals();
        }

        public void UnlockCombatBasics()
        {
            AttackAndDodgeUnlocked = true;
        }

        public void UnlockPotion()
        {
            PotionUnlocked = true;
            if (PotionCount <= 0) PotionCount = StartPotions;
        }

        public void AddMagicCrystals(int amount)
        {
            if (amount <= 0) return;
            MagicCrystals += amount;
            OnCrystalsChanged?.Invoke(MagicCrystals);
        }

        public void AddPotions(int amount)
        {
            if (amount <= 0) return;
            PotionCount = Mathf.Min(MaxPotions, PotionCount + amount);
        }

        public void UnlockShop()
        {
            ShopUnlocked = true;
        }

        public bool TryPurchaseXiaWind()
        {
            if (XiaWindUnlocked || MagicCrystals < 100) return false;
            MagicCrystals -= 100;
            XiaWindUnlocked = true;
            OnCrystalsChanged?.Invoke(MagicCrystals);
            AudioDirector.Instance?.Play(SfxId.WeaponUnlock, 0.12f);
            OnXiaWindPurchased?.Invoke();
            NotifyCallout(Loc.Get("call_xia_wind_unlocked"), new Color(0.36f, 0.96f, 0.78f));
            return true;
        }

        public void UnlockPartnerSwap()
        {
            PartnerSwapUnlocked = true;
        }

        public void UnlockLuoSkill()
        {
            LuoSkillUnlocked = true;
        }

        public void EnsureHeroActiveForTutorial(HeroId targetId)
        {
            if (ActiveHeroId == targetId) return;
            Vector3 pos = ActiveHero != null ? ActiveHero.transform.position : Vector3.zero;
            int facing = ActiveHero != null ? ActiveHero.Facing : 1;
            CancelActiveAttack();
            ActivateSingleHero(targetId, pos, facing, cancelRelayGhost: true);
        }

        public bool TryDrinkPotion()
        {
            if (!PotionUnlocked || PotionCount <= 0 || ActiveHero == null) return false;
            if (ActiveHp >= ActiveMaxHp - 0.5f) return false;

            int healAmt = Mathf.RoundToInt(ActiveMaxHp * 0.40f);
            if (ActiveHeroId == HeroId.Luo)
                LuoHp = Mathf.Min(LuoMaxHp, LuoHp + healAmt);
            else
                XiaHp = Mathf.Min(XiaMaxHp, XiaHp + healAmt);

            PotionCount--;
            AudioDirector.Instance?.Play(SfxId.WeaponUnlock, 0.08f);
            Vector3 p = ActiveHero.transform.position;
            GameFeelDirector.Instance?.SpawnShockwaveRing(p + Vector3.up * 0.9f, new Color(0.28f, 0.96f, 0.48f, 0.92f), 2.2f, 0.28f);
            GameplayUiEvents.EmitFloatingText(p + Vector3.up * 1.9f, $"+{healAmt}", new Color(0.32f, 0.98f, 0.48f), 32, 0.85f);
            OnPotionDrunk?.Invoke();
            return true;
        }

        public void UnlockFeature(string feature)
        {
            switch (feature)
            {
                case "combat": AttackAndDodgeUnlocked = true; break;
                case "swap": PartnerSwapUnlocked = true; break;
                case "potion": UnlockPotion(); break;
                case "luo_skill": UnlockLuoSkill(); break;
                // All other mechanics (heavy, parry, trait, ult) stay disabled!
            }
        }

        public void UnlockAllForTest()
        {
            AttackAndDodgeUnlocked = true;
            PartnerSwapUnlocked = true;
            UnlockPotion();
            UnlockLuoSkill();
            ShopUnlocked = true;
            XiaWindUnlocked = true;
        }

        public void RespawnAtCheckpoint(Vector3 checkpointPos)
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            PotionCount = StartPotions;
            _invulnTimer = 1.0f;
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            ActivateSingleHero(HeroId.Xia, checkpointPos, 1, cancelRelayGhost: true);
        }

        public void RestoreFromSlot(SaveSlotEntry slot)
        {
            if (slot == null) return;
            CancelActiveAttack();
            LuoHp = Mathf.Clamp(slot.luoHp > 0f ? slot.luoHp : LuoMaxHp, 1f, LuoMaxHp);
            XiaHp = Mathf.Clamp(slot.xiaHp > 0f ? slot.xiaHp : XiaMaxHp, 1f, XiaMaxHp);
            PotionCount = Mathf.Clamp(slot.potionCount, 0, MaxPotions);
            AttackAndDodgeUnlocked = slot.attackUnlocked;
            PotionUnlocked = slot.potionUnlocked;
            PartnerSwapUnlocked = slot.swapUnlocked;
            LuoSkillUnlocked = slot.luoSkillUnlocked;
            LuoSkillCooldownRemaining = 0f;
            MagicCrystals = Mathf.Max(0, slot.magicCrystals);
            ShopUnlocked = slot.shopUnlocked;
            XiaWindUnlocked = slot.xiaWindUnlocked;
            XiaSkillCooldownRemaining = 0f;
            OnCrystalsChanged?.Invoke(MagicCrystals);
            if (_skillCastRoutine != null) { StopCoroutine(_skillCastRoutine); _skillCastRoutine = null; }
            SwapCooldownRemaining = 0f;
            _invulnTimer = 0.5f;
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            HeroId targetId = slot.activeHeroId == (int)HeroId.Luo ? HeroId.Luo : HeroId.Xia;
            ActivateSingleHero(targetId, new Vector3(slot.heroX, slot.heroY, 0f), 1, cancelRelayGhost: true);
            RefreshHeldWeaponVisuals();
        }

        public void GrantCombatEnergy(float luoRage, float xiaForge, float ultimate)
        {
            // Disabled in V15
        }

        public void TriggerLuoRedHotShirtlessBurst()
        {
            if (IsLuoRedHot) return;
            LuoRageGauge = 0f;
            _luoRedHotRemaining = CombatTuning.LuoRedHotDuration;
            TotalLuoRedHotBursts++;
            AddStylePoints(0f);

            luoHero?.anim?.SetAlternateForm(true);
            RefreshHeldWeaponVisuals();

            if (luoHero != null && luoHero.gameObject.activeInHierarchy)
            {
                Vector3 p = luoHero.transform.position;
                AudioDirector.Instance?.Play(SfxId.ShieldBreak, -0.08f);
                GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
                GameFeelDirector.Instance?.TriggerShake(0.32f, 0.28f);
                GameFeelDirector.Instance?.SpawnShockwaveRing(p + Vector3.up * 1.1f, new Color(1f, 0.22f, 0.12f, 1f), 3.8f, 0.32f);
                // Shirt-shattering blast knocks nearby enemies back!
                DealRadial360Area(p + Vector3.up * 1.0f, 3.0f, 28f, 42f, new Vector2(8.5f, 5.5f), breaksShield: true, causesBowling: false);
            }
            NotifyCallout(Loc.Get("call_luo_burst"), new Color(1f, 0.28f, 0.18f));
        }

        private void EndLuoRedHot()
        {
            _luoRedHotRemaining = 0f;
            luoHero?.anim?.SetAlternateForm(false);
            RefreshHeldWeaponVisuals();
        }

        public void TriggerXiaForgeOverdrive()
        {
            if (IsXiaOverdrive) return;
            XiaForgeGauge = 0f;
            _xiaOverdriveRemaining = CombatTuning.XiaOverdriveDuration;
            TotalXiaOverdrives++;
            AddStylePoints(0f);

            xiaHero?.anim?.SetShoulderCannonActive(true);
            if (xiaHero != null && xiaHero.gameObject.activeInHierarchy)
            {
                Vector3 p = xiaHero.transform.position;
                AudioDirector.Instance?.Play(SfxId.WeaponUnlock, 0.08f);
                GameFeelDirector.Instance?.TriggerShake(0.22f, 0.20f);
                GameFeelDirector.Instance?.EmitElectricBurst(p + Vector3.up * 1.15f, new Color(0.35f, 0.92f, 1f, 1f), 14);
                GameFeelDirector.Instance?.SpawnShockwaveRing(p + Vector3.up * 1.0f, new Color(0.35f, 0.92f, 1f, 0.80f), 2.8f, 0.26f);
                FireDwarfShoulderCannonVolley(2);
            }
            NotifyCallout(Loc.Get("call_xia_burst"), new Color(0.38f, 0.94f, 1f));
        }

        private void EndXiaOverdrive()
        {
            _xiaOverdriveRemaining = 0f;
            xiaHero?.anim?.SetShoulderCannonActive(false);
        }

        private void FireDwarfShoulderCannonVolley(int count = 2)
        {
            if (xiaHero == null || !xiaHero.gameObject.activeInHierarchy) return;
            xiaHero.anim?.TriggerShoulderCannonRecoil();
            int dir = xiaHero.Facing;
            Vector3 muzzle = xiaHero.transform.position + new Vector3(dir * 0.45f, 1.55f, 0f);
            GameFeelDirector.Instance?.SpawnMuzzleFlash(muzzle, dir, new Color(0.40f, 0.94f, 1f, 1f));

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("DwarfRuneBolt");
                go.transform.position = muzzle + new Vector3(0f, i * 0.16f, 0f);
                go.transform.localScale = Vector3.one * 0.65f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = runeBoltSprite != null ? runeBoltSprite : Texture2DSpriteCache.WhiteSquare;
                if (GameFeelDirector.Instance != null && GameFeelDirector.Instance.additiveVfxMaterial != null)
                    sr.sharedMaterial = GameFeelDirector.Instance.additiveVfxMaterial;
                sr.sortingOrder = SortingOrder.Projectiles + 1;
                var bolt = go.AddComponent<DwarfRuneBolt2D>();
                float spreadY = (i - (count - 1) * 0.5f) * 3.5f;
                bolt.velocity = new Vector2(dir * 16.5f, 2.2f + spreadY);
            }
            AudioDirector.Instance?.Play(SfxId.NailFire, 0.18f);
        }

        public bool TryUnleashUltimate() => false;

        private IEnumerator LuoEarthshatterUltimateRoutine()
        {
            NotifyCallout(Loc.Get("call_luo_ult"), new Color(1f, 0.35f, 0.16f));
            AudioDirector.Instance?.Play(SfxId.ShieldBreak, -0.12f);
            GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
            Camera.main?.GetComponent<ParallaxCameraRig2D>()?.TriggerFocusZoom(-0.42f, 0.65f);
            ActiveHero.anim?.PlayAttackPose(0.65f, useSecondaryPose: true, 110f, -65f, AttackMotionStyle.OverheadSmash);
            GrantCombatEnergy(luoRage: 12f, xiaForge: 0f, ultimate: 0f);

            int dir = ActiveHero.Facing;
            Vector3 origin = ActiveHero.transform.position;
            var hitCounts = new Dictionary<EnemyActor2D, int>();
            for (int wave = 0; wave < 3; wave++)
            {
                Vector3 blastCenter = origin + new Vector3(dir * (1.5f + wave * 2.4f), 0.15f, 0f);
                GameFeelDirector.Instance?.TriggerShake(0.32f, 0.22f);
                GameFeelDirector.Instance?.SpawnGroundCrater(blastCenter, 1.35f + wave * 0.25f);
                GameFeelDirector.Instance?.EmitFlameEmbers(blastCenter + Vector3.up * 0.55f, new Color(1f, 0.36f, 0.14f, 0.95f), 10);
                GameFeelDirector.Instance?.SpawnShockwaveRing(blastCenter, new Color(1f, 0.42f, 0.16f, 0.85f), 3.1f + wave * 0.45f, 0.28f, flatGround: true);
                GameFeelDirector.Instance?.SpawnSlashArc(blastCenter + Vector3.up * 0.9f, dir, new Color(1f, 0.72f, 0.22f, 0.90f), 2.1f, 32f, isHeavy: true);
                DealUltimateWaveArea(blastCenter + Vector3.up * 0.8f, 2.8f, 62f, 55f, new Vector2(dir * 13.5f, 9.5f), hitCounts);
                yield return new WaitForSeconds(0.11f);
            }
        }

        private void DealUltimateWaveArea(Vector3 center, float radius, float baseDmg, float poise, Vector2 knockSpeed, Dictionary<EnemyActor2D, int> hitCounts)
        {
            BreakableProp2D.HitPropsNear(center, radius + 0.3f);
            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                float dx = Mathf.Abs(enemy.transform.position.x - center.x);
                float dy = Mathf.Abs(enemy.transform.position.y - center.y);
                if (dx <= radius && dy <= StreetBounds.LaneWideHitTolerance)
                {
                    hitCounts.TryGetValue(enemy, out int c);
                    hitCounts[enemy] = c + 1;
                    float mult = c == 0 ? 1f : 0.85f;
                    int outDir = enemy.transform.position.x >= center.x ? 1 : -1;
                    enemy.ApplyLaunchAndHit(baseDmg * mult, poise, new Vector2(outDir * Mathf.Abs(knockSpeed.x), knockSpeed.y),
                        breaksShield: true, startBowling: true);
                    hits++;
                }
            }
            RegisterLandedHits(hits, heavyFeel: true);
        }

        private IEnumerator XiaTenThousandNailsUltimateRoutine()
        {
            NotifyCallout(Loc.Get("call_xia_ult"), new Color(0.42f, 0.95f, 1f));
            AudioDirector.Instance?.Play(SfxId.WeaponUnlock, 0.05f);
            GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
            Camera.main?.GetComponent<ParallaxCameraRig2D>()?.TriggerFocusZoom(-0.38f, 0.60f);
            GrantCombatEnergy(luoRage: 0f, xiaForge: 12f, ultimate: 0f);

            int dir = ActiveHero.Facing;
            Vector3 origin = ActiveHero.transform.position;
            // Opening dwarven shock-mine launch!
            GameFeelDirector.Instance?.EmitElectricBurst(origin + Vector3.up * 0.8f, new Color(0.42f, 0.95f, 1f, 1f), 14);
            GameFeelDirector.Instance?.SpawnShockwaveRing(origin + Vector3.up * 0.8f, new Color(1f, 0.86f, 0.24f, 0.85f), 3.2f, 0.24f);
            DealRadial360Area(origin + Vector3.up * 0.9f, 3.2f, 38f, 36f, new Vector2(4.0f, 9.2f), breaksShield: true, causesBowling: false);

            // Rapid 6-volley x 2 golden piercing rune-nail storm (13 dmg each -> ~170-194 max on Boss)!
            for (int i = 0; i < 6; i++)
            {
                if (ActiveHero == null) break;
                ActiveHero.anim?.PlayAttackPose(0.15f, useSecondaryPose: false, 5f, 20f, AttackMotionStyle.ShotgunNailFan);
                GameFeelDirector.Instance?.SpawnMuzzleFlash(ActiveHero.transform.position + new Vector3(dir * 0.86f, 1.15f, 0f), dir, new Color(1f, 0.90f, 0.35f, 1f));
                SpawnNailProjectile(ActiveHero, dir, (i - 2.5f) * 5.0f, 25f, 13f, 14f, pins: true, pierce: 3);
                SpawnNailProjectile(ActiveHero, dir, -(i - 2.5f) * 3.5f, 24f, 13f, 12f, pins: true, pierce: 3);
                if (IsXiaOverdrive) FireDwarfShoulderCannonVolley(1);
                yield return new WaitForSeconds(0.06f);
            }
        }

        public void ArmChainWindow(EnemyActor2D dazedEnemy)
        {
            // Disabled in V15
        }

        public void GrantInvulnerability(float seconds) => _invulnTimer = Mathf.Max(_invulnTimer, seconds);
        public void NotifyCallout(string text, Color color) => OnCombatCallout?.Invoke(text, color);

        public string GetCurrentMovesetBanner()
        {
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, EffectiveWeapon, false);
            return Loc.IsZh ? ms.StyleSummaryZh : ms.StyleSummaryEn;
        }

        private void CancelActiveAttack()
        {
            CurrentAttackPhase = AttackPhase.None;
            _phaseTimer = 0f;
            _bufferedAttackTimer = 0f;
            _comboCommitLock = 0f;
            _attackCooldown = 0f;
            ActiveHero?.SetCombatMovementLock(false);
        }

        private void BeginAttackStateMachine(HeroId heroId, MoveStepSpec step, Color slashColor, bool isSignature, bool isFinisher)
        {
            AutoSnapMeleeFacing();
            _pendingHeroId = heroId;
            _pendingStep = step;
            _pendingSlashColor = slashColor;
            _pendingIsSignature = isSignature;
            _pendingIsFinisher = isFinisher;

            float startup = isSignature ? 0.14f
                : (isFinisher ? 0.18f
                : (heroId == HeroId.Luo ? (EffectiveWeapon == WeaponId.Hammer ? 0.14f : 0.11f) : 0.08f));

            CurrentAttackPhase = AttackPhase.Startup;
            _phaseTimer = startup;
            _midAttackWindowTimer = startup + step.Cooldown + 0.18f;
            ActiveHero?.SetCombatMovementLock(true);
            ActiveHero?.anim?.PlayAnticipationPose(startup, step.Style);
            AudioDirector.Instance?.Play(heroId == HeroId.Luo || isSignature ? SfxId.SwingHeavy : SfxId.SwingLight, -0.06f);
        }

        private void TickAttackStateMachine(float dt)
        {
            if (_bufferedAttackTimer > 0f)
                _bufferedAttackTimer -= dt;

            if (CurrentAttackPhase == AttackPhase.None)
                return;

            _phaseTimer -= dt;
            if (CurrentAttackPhase == AttackPhase.Startup)
            {
                if (_phaseTimer <= 0f)
                {
                    CurrentAttackPhase = AttackPhase.Active;
                    // Fire active damage frame!
                    if (_pendingIsSignature)
                    {
                        TotalSignatureMoves++;
                        GrantCombatEnergy(_pendingHeroId == HeroId.Luo ? CombatTuning.TraitPerHeavyHit : 0f,
                            _pendingHeroId == HeroId.Xia ? CombatTuning.TraitPerHeavyHit : 0f, CombatTuning.UltPerHeavyHit);
                        if (_pendingHeroId == HeroId.Xia && IsXiaOverdrive)
                            FireDwarfShoulderCannonVolley(2);
                        GameFeelDirector.Instance?.SpawnShockwaveRing(ActiveHero.transform.position + Vector3.up * 0.9f, _pendingSlashColor, 1.8f, 0.18f);
                    }
                    else
                    {
                        if (_pendingHeroId == HeroId.Xia && !ActiveHero.IsGrounded)
                            ActiveHero.TriggerAirHang(0.28f);
                        if (_pendingHeroId == HeroId.Xia && IsXiaOverdrive)
                            FireDwarfShoulderCannonVolley(1);
                    }

                    ExecuteMoveHitbox(ActiveHero, _pendingHeroId, _pendingStep, _pendingSlashColor, isBonusRelay: false);

                    float cdMul = (_pendingHeroId == HeroId.Xia && IsXiaOverdrive && !_pendingIsSignature) ? 0.78f : 1f;
                    _recoveryTotalDuration = _pendingIsFinisher
                        ? 0.55f
                        : _pendingStep.Cooldown * cdMul;
                    _phaseTimer = _recoveryTotalDuration;
                    _attackCooldown = _recoveryTotalDuration;
                    CurrentAttackPhase = AttackPhase.Recovery;
                }
            }
            else if (CurrentAttackPhase == AttackPhase.Recovery)
            {
                // Keep movement locked for the first 70% of recovery so swings feel committed & deliberate!
                bool stillCommitted = _phaseTimer > _recoveryTotalDuration * 0.30f;
                ActiveHero?.SetCombatMovementLock(stillCommitted);

                if (_phaseTimer <= 0f)
                {
                    CurrentAttackPhase = AttackPhase.None;
                    ActiveHero?.SetCombatMovementLock(false);
                    if (_bufferedAttackTimer > 0f)
                    {
                        _bufferedAttackTimer = 0f;
                        PerformNormalComboStep();
                    }
                }
            }
        }

        private void Update()
        {
            var input = InputIntentSource.Instance;
            float dt = Time.deltaTime;

            if (SwapCooldownRemaining > 0f) SwapCooldownRemaining = Mathf.Max(0f, SwapCooldownRemaining - dt);
            if (LuoSkillCooldownRemaining > 0f) LuoSkillCooldownRemaining = Mathf.Max(0f, LuoSkillCooldownRemaining - dt);
            if (XiaSkillCooldownRemaining > 0f) XiaSkillCooldownRemaining = Mathf.Max(0f, XiaSkillCooldownRemaining - dt);
            if (DualRelayCooldownRemaining > 0f) DualRelayCooldownRemaining = Mathf.Max(0f, DualRelayCooldownRemaining - dt);
            if (ChainWindowRemaining > 0f) ChainWindowRemaining = Mathf.Max(0f, ChainWindowRemaining - dt);
            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_comboCommitLock > 0f) _comboCommitLock -= dt;
            if (_midAttackWindowTimer > 0f) _midAttackWindowTimer -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;

            // Tick Luo Red-Hot Shirtless Berserk Timer & Crimson Flame Embers VFX!
            if (_luoRedHotRemaining > 0f)
            {
                _luoRedHotRemaining -= dt;
                _luoSteamVfxTimer -= dt;
                if (_luoSteamVfxTimer <= 0f && luoHero != null && luoHero.gameObject.activeInHierarchy)
                {
                    _luoSteamVfxTimer = 0.18f;
                    GameFeelDirector.Instance?.EmitFlameEmbers(luoHero.transform.position + Vector3.up * 0.85f,
                        new Color(1f, 0.34f, 0.14f, 0.85f), 3);
                }
                if (_luoRedHotRemaining <= 0f)
                    EndLuoRedHot();
            }

            // Tick Xia Dwarven Forge Overdrive Timer!
            if (_xiaOverdriveRemaining > 0f)
            {
                _xiaOverdriveRemaining -= dt;
                if (_xiaOverdriveRemaining <= 0f)
                    EndXiaOverdrive();
            }

            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }

            if (_comboCounterDecay > 0f)
            {
                _comboCounterDecay -= dt;
                if (_comboCounterDecay <= 0f)
                {
                    ComboHits = 0;
                }
            }

            if (NailAmmo < CombatTuning.NailPistolMaxAmmo && _comboCounterDecay <= 0f)
            {
                _nailReloadTimer += dt;
                if (_nailReloadTimer >= 0.55f)
                {
                    _nailReloadTimer = 0f;
                    NailAmmo++;
                }
            }

            if (ActiveHero == null || (GameFeelDirector.Instance != null && (GameFeelDirector.Instance.IsPaused || GameFeelDirector.Instance.IsTutorialModalPaused)))
                return;

            ActiveHero.TickActiveHero(input, dt);

            if (input == null || !input.ControlsEnabled) return;

            if (input.HealPotionPressed)
                TryDrinkPotion();

            if (input.PickupPressed)
            {
                int found = LootDrop2D.CollectNearby(ActiveHero.transform.position, out int cGain, out int pGain);
                if (found > 0)
                {
                    Vector3 popPos = ActiveHero.transform.position + Vector3.up * 1.95f;
                    if (cGain > 0)
                    {
                        AddMagicCrystals(cGain);
                        GameplayUiEvents.EmitFloatingText(popPos,
                            string.Format(Loc.Get("pop_crystal_gain"), cGain), new Color(0.45f, 0.92f, 1f), 28, 0.85f);
                        popPos += Vector3.up * 0.55f;
                    }
                    if (pGain > 0)
                    {
                        AddPotions(pGain);
                        GameplayUiEvents.EmitFloatingText(popPos,
                            string.Format(Loc.Get("pop_potion_gain"), pGain), new Color(0.38f, 0.98f, 0.56f), 28, 0.85f);
                    }
                }
            }

            if (input.SkillPressed && !IsCastingSkill)
            {
                if (ActiveHeroId == HeroId.Luo) TryCastLuoAoeSkill();
                else TryCastXiaWindSkill();
            }

            if (input.SwapPressed && !IsCastingSkill)
            {
                if (TryExecuteSwap() != SwapActionKind.None)
                    CancelActiveAttack();
            }

            if (input.DashPressed && !IsCastingSkill)
                CancelActiveAttack();

            TickAttackStateMachine(dt);

            if (!ActiveHero.IsSlamDiving && !IsCastingSkill && AttackAndDodgeUnlocked)
            {
                if (input.AttackPressed)
                {
                    if (CurrentAttackPhase == AttackPhase.None && _attackCooldown <= 0f && _comboCommitLock <= 0f)
                        PerformNormalComboStep();
                    else if (CurrentAttackPhase == AttackPhase.Recovery && _phaseTimer <= 0.14f)
                        _bufferedAttackTimer = 0.14f;
                }
            }
        }

        public void UnlockAndEquipWeapon(WeaponId id)
        {
            // Disabled in V15 (fixed innate hero loadouts)
        }

        public void CycleUnlockedWeapon()
        {
            // Disabled in V15 (fixed innate hero loadouts)
        }

        public void FreezeHeroForTutorial()
        {
            CancelActiveAttack();
            ActiveHero?.StopMotionInstant();
        }

        private void RefreshHeldWeaponVisuals()
        {
            // V16 Fixed Hero Loadouts: Luo = Octagon Hammer (uses integrated LuoHammer sheet automatically if present!), Xia = Bare Fists!
            bool luoHasIntegratedSheet = luoHero != null && luoHero.anim != null && luoHero.anim.armedIdleSprite == null;
            Sprite luoWpn = luoHasIntegratedSheet ? null : hammerSprite;
            luoHero?.anim?.SetWeaponContext(HeroId.Luo, WeaponId.Hammer, luoWpn, 0.56f, 14f, 32f, Vector2.zero);
            xiaHero?.anim?.SetWeaponContext(HeroId.Xia, WeaponId.None, null, 0.40f, 0f, 0f, Vector2.zero);
        }

        private void ActivateSingleHero(HeroId nextId, Vector3 pos, int facing, bool cancelRelayGhost)
        {
            if (cancelRelayGhost && _relayGhostRoutine != null)
            {
                StopCoroutine(_relayGhostRoutine);
                _relayGhostRoutine = null;
            }

            ActiveHeroId = nextId;
            var active = ActiveHero;
            var standby = StandbyHero;

            if (cancelRelayGhost && standby != null)
            {
                ResetHeroRendererAlpha(standby);
                standby.gameObject.SetActive(false);
            }

            if (active != null)
            {
                ResetHeroRendererAlpha(active);
                active.TeleportTo(pos);
                active.gameObject.SetActive(true);
                active.anim?.SetFacing(facing);
            }
            RefreshHeldWeaponVisuals();

            // Auto-pop stored full gauge upon tag-in!
            if (nextId == HeroId.Luo && LuoRageGauge >= CombatTuning.MaxTraitGauge && !IsLuoRedHot)
                TriggerLuoRedHotShirtlessBurst();
            else if (nextId == HeroId.Xia && XiaForgeGauge >= CombatTuning.MaxTraitGauge && !IsXiaOverdrive)
                TriggerXiaForgeOverdrive();
        }

        private static void ResetHeroRendererAlpha(HeroController2D h)
        {
            if (h == null || h.anim == null) return;
            if (h.anim.bodyRenderer != null)
            {
                h.anim.bodyRenderer.color = Color.white;
                h.anim.bodyRenderer.sortingOrder = SortingOrder.ActiveHero;
            }
        }

        private IEnumerator RunOutgoingRelayAssistRoutine(HeroController2D outgoing, HeroId outgoingId, int dir)
        {
            if (outgoing == null) yield break;
            outgoing.gameObject.SetActive(true);
            if (outgoing.anim != null && outgoing.anim.bodyRenderer != null)
            {
                outgoing.anim.bodyRenderer.sortingOrder = SortingOrder.AssistGhostHero;
                outgoing.anim.bodyRenderer.color = new Color(0.85f, 0.94f, 1f, 0.88f);
            }

            var ms = CombatCatalog.GetMoveset(outgoingId, CurrentWeapon, outgoingId == HeroId.Luo && IsLuoRedHot);
            outgoing.anim?.PlayAttackPose(0.45f, useSecondaryPose: true, 85f, -55f, ms.HoldSignatureMove.Style);
            outgoing.ApplyImpulse(new Vector2(dir * 3.5f, 0f));

            yield return new WaitForSeconds(0.14f);
            if (outgoing != null && ActiveHero != outgoing)
                ExecuteMoveHitbox(outgoing, outgoingId, ms.HoldSignatureMove, ms.SlashColor, isBonusRelay: true);

            float fade = 0.34f;
            while (fade > 0f && outgoing != null && ActiveHero != outgoing)
            {
                fade -= Time.deltaTime;
                if (outgoing.anim != null && outgoing.anim.bodyRenderer != null)
                {
                    Color c = outgoing.anim.bodyRenderer.color;
                    c.a = Mathf.Clamp01(fade / 0.34f) * 0.85f;
                    outgoing.anim.bodyRenderer.color = c;
                }
                yield return null;
            }

            if (outgoing != null && ActiveHero != outgoing)
            {
                ResetHeroRendererAlpha(outgoing);
                outgoing.gameObject.SetActive(false);
            }
            _relayGhostRoutine = null;
        }

        private void StartDualRelayGhost(HeroController2D outgoingHero, HeroId outgoingId, int dir)
        {
            TotalDualRelays++;
            if (_relayGhostRoutine != null) StopCoroutine(_relayGhostRoutine);
            _relayGhostRoutine = StartCoroutine(RunOutgoingRelayAssistRoutine(outgoingHero, outgoingId, dir));
        }

        public SwapActionKind TryExecuteSwap()
        {
            if (!PartnerSwapUnlocked) return SwapActionKind.None;
            var outgoingHero = ActiveHero;
            var standbyId = ActiveHeroId == HeroId.Luo ? HeroId.Xia : HeroId.Luo;
            float standbyHp = standbyId == HeroId.Luo ? LuoHp : XiaHp;
            if (standbyHp <= 0f || outgoingHero == null) return SwapActionKind.None;
            if (SwapCooldownRemaining > 0f) return SwapActionKind.None;

            // PURE PARTNER SWAP ONLY (zero parry, zero bullet-time, zero tag-in combo attack!)
            SwapCooldownRemaining = 0.80f;
            _comboStep = 0;
            Vector3 pos = outgoingHero.transform.position;
            int facing = outgoingHero.Facing;
            ActivateSingleHero(standbyId, pos, facing, cancelRelayGhost: true);
            GrantInvulnerability(0.15f);
            AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
            return SwapActionKind.NormalTag;
        }

        private void ExecuteSwapEntryMove(HeroId heroId, bool isChain)
        {
            if (ActiveHero == null) return;
            var ms = CombatCatalog.GetMoveset(heroId, CurrentWeapon, heroId == HeroId.Luo && IsLuoRedHot);
            var step = isChain ? ms.ChainFinisherMove : ms.TagInMove;

            if (heroId == HeroId.Xia)
            {
                int cleared = CombatTokenPool.ClearEnemyProjectilesNear(ActiveHero.transform.position + Vector3.up * 0.9f, 3.8f);
                TotalProjectilesCleared += cleared;
                if (IsXiaOverdrive) FireDwarfShoulderCannonVolley(2);
            }

            ExecuteMoveHitbox(ActiveHero, heroId, step, ms.SlashColor, isBonusRelay: false);
        }

        private void AutoSnapMeleeFacing()
        {
            var input = InputIntentSource.Instance;
            if (ActiveHero == null || (input != null && Mathf.Abs(input.MoveX) > 0.25f))
                return;

            int curDir = ActiveHero.Facing;
            bool enemyInFront = false;
            EnemyActor2D closeBehind = null;
            float bestBackDist = 1.9f;

            foreach (var e in EnemyActor2D.ActiveEnemies)
            {
                if (e == null || e.IsDead) continue;
                float dx = e.transform.position.x - ActiveHero.transform.position.x;
                if (Mathf.Sign(dx) == curDir && Mathf.Abs(dx) <= 2.6f)
                    enemyInFront = true;
                else if (Mathf.Sign(dx) != curDir && Mathf.Abs(dx) <= bestBackDist)
                {
                    bestBackDist = Mathf.Abs(dx);
                    closeBehind = e;
                }
            }

            if (!enemyInFront && closeBehind != null)
                ActiveHero.anim?.SetFacing(-curDir);
        }

        public bool TryCastLuoAoeSkill()
        {
            if (!LuoSkillUnlocked || ActiveHeroId != HeroId.Luo || ActiveHero == null) return false;
            if (LuoSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;

            CancelActiveAttack();
            LuoSkillCooldownRemaining = LuoSkillCooldownDuration;
            OnLuoSkillCast?.Invoke();
            _skillCastRoutine = StartCoroutine(RunLuoAoeSkillRoutine());
            return true;
        }

        private IEnumerator RunLuoAoeSkillRoutine()
        {
            var actor = luoHero;
            if (actor == null) { _skillCastRoutine = null; yield break; }

            actor.SetCombatMovementLock(true);
            GrantInvulnerability(0.50f);
            actor.anim?.PlaySkillPose(0.48f);
            AudioDirector.Instance?.Play(SfxId.SwingHeavy, -0.10f);

            // Brief heroic leap-coil before earthshatter slam
            float t = 0f;
            const float windupDur = 0.15f;
            while (t < windupDur && actor != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windupDur);
                actor.anim?.SetAltitude(Mathf.Sin(u * Mathf.PI) * 0.42f);
                yield return null;
            }
            if (actor != null)
            {
                actor.anim?.SetAltitude(0f);
                actor.anim?.TriggerLandingSquash(0.12f);
                Vector3 impactPos = actor.transform.position;
                GameFeelDirector.Instance?.SpawnLuoSkillQuake(impactPos, 1.72f);
                GameFeelDirector.Instance?.TriggerShake(0.34f, 0.24f);
                AudioDirector.Instance?.Play(SfxId.HammerHit, -0.06f);
                DealRadial360Area(impactPos + Vector3.up * 0.6f, 4.9f, 68f, 55f,
                    new Vector2(4.4f, 1.6f), breaksShield: false, causesBowling: false, shieldDamage: 60f, addsStunStack: true);
            }

            yield return new WaitForSeconds(0.28f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }

        public bool TryCastXiaWindSkill()
        {
            if (!XiaWindUnlocked || ActiveHeroId != HeroId.Xia || ActiveHero == null) return false;
            if (XiaSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;

            CancelActiveAttack();
            XiaSkillCooldownRemaining = XiaSkillCooldownDuration;
            OnXiaSkillCast?.Invoke();
            _skillCastRoutine = StartCoroutine(RunXiaWindSkillRoutine());
            return true;
        }

        private IEnumerator RunXiaWindSkillRoutine()
        {
            var actor = xiaHero;
            if (actor == null) { _skillCastRoutine = null; yield break; }

            int dir = actor.Facing;
            actor.SetCombatMovementLock(true);
            GrantInvulnerability(0.35f);
            actor.anim?.PlayAttackPose(0.42f, useSecondaryPose: true, 165f, -165f, AttackMotionStyle.Whirlwind360);
            AudioDirector.Instance?.Play(SfxId.SwingLight, 0.14f);

            // Brief wind-gathering coil
            float t = 0f;
            const float windupDur = 0.12f;
            while (t < windupDur && actor != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windupDur);
                actor.anim?.SetAltitude(Mathf.Sin(u * Mathf.PI) * 0.24f);
                yield return null;
            }
            if (actor != null)
            {
                actor.anim?.SetAltitude(0f);
                Vector3 impactPos = actor.transform.position + new Vector3(dir * 2.4f, 0f, 0f);
                impactPos.x = Mathf.Clamp(impactPos.x, 0.9f, StreetBounds.WorldLength - 0.9f);
                GameFeelDirector.Instance?.SpawnXiaWindVortex(impactPos, 1.55f);
                GameFeelDirector.Instance?.TriggerShake(0.22f, 0.18f);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh, 0.16f);

                // Gently pull enemies within 4.2f toward vortex center + deal Wind AoE damage
                float heroGroundY = actor.transform.position.y;
                BreakableProp2D.HitPropsNear(new Vector3(impactPos.x, heroGroundY, 0f), 4.2f);
                int hits = 0;
                for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    var enemy = EnemyActor2D.ActiveEnemies[i];
                    if (enemy == null || enemy.IsDead) continue;
                    float dx = enemy.transform.position.x - impactPos.x;
                    float dy = Mathf.Abs(enemy.transform.position.y - heroGroundY);
                    if (Mathf.Abs(dx) <= 4.2f && dy <= StreetBounds.LaneWideHitTolerance)
                    {
                        int pullDir = dx > 0.25f ? -1 : (dx < -0.25f ? 1 : 0);
                        enemy.ApplyLaunchAndHit(48f, 34f, new Vector2(pullDir * 3.8f, 1.1f),
                            breaksShield: false, startBowling: false, canDetonateNails: false, shieldDamage: 18f, addsStunStack: false);
                        hits++;
                    }
                }
                RegisterLandedHits(hits, heavyFeel: true);
            }

            yield return new WaitForSeconds(0.24f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }

        private void PerformNormalComboStep()
        {
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, EffectiveWeapon, false);
            int len = ms.NormalCombo.Length;
            var step = ms.NormalCombo[_comboStep % len];
            bool isFinisher = (_comboStep % len) == len - 1;
            _comboResetTimer = 1.0f;
            _comboStep = (_comboStep + 1) % len;
            Color slashCol = (ActiveHeroId == HeroId.Xia && XiaWindUnlocked)
                ? new Color(0.32f, 0.96f, 0.78f)
                : ms.SlashColor;
            BeginAttackStateMachine(ActiveHeroId, step, slashCol, isSignature: false, isFinisher: isFinisher);
        }

        public void PerformHoldSignatureSkill()
        {
            // Disabled in V15
        }

        private void ExecuteMoveHitbox(HeroController2D actor, HeroId heroId, MoveStepSpec step, Color slashColor, bool isBonusRelay)
        {
            if (actor == null) return;
            int dir = actor.Facing;
            // CombatCatalog.LuoRedHotBerserkMoveset is the single source of truth (no double multiplier!)
            float finalDmg = step.Damage;
            float finalPoise = step.PoiseDamage;

            bool secondaryPose = step.Style == AttackMotionStyle.OverheadSmash
                                 || step.Style == AttackMotionStyle.SlideCharge
                                 || step.Style == AttackMotionStyle.Whirlwind360;

            actor.anim?.PlayAttackPose(Mathf.Max(0.20f, step.Cooldown * 0.9f), secondaryPose, step.SwingStartDeg, step.SwingEndDeg, step.Style);

            if (Mathf.Abs(step.LungeSpeed) > 0.2f && !isBonusRelay)
            {
                float vy = step.Style == AttackMotionStyle.BackflipSnipe && step.LungeSpeed < -5f ? 4.2f : (actor.IsGrounded ? 0f : 0.6f);
                actor.ApplyCombatLunge(new Vector2(dir * step.LungeSpeed, vy), 0.18f);
            }

            if (step.Style == AttackMotionStyle.ShotgunNailFan || step.Style == AttackMotionStyle.BackflipSnipe)
            {
                if (NailAmmo > 0)
                {
                    NailAmmo--;
                    AudioDirector.Instance?.Play(SfxId.PistolFire);
                    Vector3 muzzlePos = actor.transform.position + new Vector3(dir * 0.88f, 1.15f, 0f);
                    GameFeelDirector.Instance?.SpawnMuzzleFlash(muzzlePos, dir, new Color(1f, 0.90f, 0.35f, 1f));
                    if (step.Style == AttackMotionStyle.ShotgunNailFan)
                    {
                        bool heavyFan = step.Damage >= 45f;
                        int pellets = heavyFan ? 5 : 3;
                        float pelletDmg = finalDmg / pellets;
                        for (int i = 0; i < pellets; i++)
                        {
                            float ang = (i - (pellets - 1) * 0.5f) * 8.5f;
                            SpawnNailProjectile(actor, dir, ang, 17f, pelletDmg, finalPoise * 0.40f, pins: true, pierce: 1);
                        }
                        if (!heavyFan)
                        {
                            GameFeelDirector.Instance?.SpawnShockwaveRing(actor.transform.position + new Vector3(dir * 1.1f, 1.0f, 0f), slashColor, 1.6f, 0.15f);
                            DealMeleeArea(actor.transform.position + new Vector3(dir * 1.2f, 1.0f, 0f), 1.45f, finalDmg * 0.25f, finalPoise * 0.6f,
                                new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false);
                        }
                    }
                    else
                    {
                        int burst = step.Damage >= 40f ? 3 : 1;
                        for (int b = 0; b < burst; b++)
                        {
                            SpawnNailProjectile(actor, dir, (b - (burst - 1) * 0.5f) * 3.5f, 24f, finalDmg / burst,
                                finalPoise * 0.65f, pins: true, pierce: 2);
                        }
                    }
                    return;
                }
            }

            AudioDirector.Instance?.Play(heroId == HeroId.Luo || step.BreaksShield ? SfxId.SwingHeavy : SfxId.SwingLight);
            Vector3 heroPos = actor.transform.position;

            bool addsStun = (heroId == HeroId.Luo && EffectiveWeapon == WeaponId.Hammer);
            float effectiveReach = step.Reach + (heroId == HeroId.Xia && XiaWindUnlocked ? 0.35f : 0f);
            switch (step.Style)
            {
                case AttackMotionStyle.Whirlwind360:
                    GameFeelDirector.Instance?.SpawnShockwaveRing(heroPos + Vector3.up * 0.9f, slashColor, effectiveReach * 1.20f, 0.20f);
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + Vector3.up * 0.95f, dir, slashColor, 1.75f, 0f, isHeavy: true, isSpin: true);
                    DealRadial360Area(heroPos + Vector3.up * 0.95f, effectiveReach, finalDmg, finalPoise, step.KnockVelocity, step.BreaksShield, false, step.ShieldDamage, addsStun);
                    break;

                case AttackMotionStyle.HookPull:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 2.1f, 1.0f, 0f), -dir, slashColor, 1.85f, 0f, isHeavy: true);
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 0.95f, 0f), effectiveReach * 0.62f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun);
                    break;

                case AttackMotionStyle.OverheadSmash:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 1.1f, 1.15f, 0f), dir, slashColor, 1.90f, -32f, isHeavy: true);
                    GameFeelDirector.Instance?.SpawnGroundCrater(heroPos + new Vector3(dir * 1.25f, 0.04f, 0f), 1.05f);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(heroPos + new Vector3(dir * 1.25f, 0.12f, 0f), slashColor, effectiveReach * 1.15f, 0.24f, flatGround: true);
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 0.85f, 0f), effectiveReach * 0.78f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun);
                    break;

                case AttackMotionStyle.UppercutLaunch:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 0.95f, 1.25f, 0f), dir, slashColor, 1.65f, 45f, isHeavy: step.BreaksShield);
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 1.05f, 0f), effectiveReach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun);
                    break;

                default:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * (effectiveReach * 0.58f), 0.95f, 0f), dir, slashColor, 1.45f, 0f, isHeavy: step.BreaksShield || step.ShieldDamage > 0f);
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.58f), 0.95f, 0f), effectiveReach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun);
                    break;
            }
        }

        private void SpawnNailProjectile(HeroController2D actor, int dir, float spreadDeg, float speed, float dmg, float poise, bool pins, int pierce)
        {
            var go = new GameObject("HeroNailShot");
            go.transform.position = actor.transform.position + new Vector3(dir * 0.82f, 1.15f, 0f);
            go.transform.localScale = new Vector3(dir * 0.85f, 0.85f, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, spreadDeg * dir);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = nailProjSprite != null ? nailProjSprite : Texture2DSpriteCache.WhiteSquare;
            sr.sortingOrder = SortingOrder.Projectiles;

            float rad = spreadDeg * Mathf.Deg2Rad;
            var nail = go.AddComponent<HeroNailProjectile2D>();
            nail.nailSprite = nailProjSprite;
            nail.velocity = new Vector2(dir * Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed);
            nail.damage = dmg;
            nail.poiseDamage = poise;
            nail.pinsTarget = pins;
            nail.pierceRemaining = pierce;
        }

        private void HandleMeteorSlamImpact(HeroController2D hero, Vector3 impactPos)
        {
            AudioDirector.Instance?.Play(SfxId.HitFleshHeavy);
            GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopHeavy);
            GameFeelDirector.Instance?.TriggerShake(0.28f, 0.24f);
            GameFeelDirector.Instance?.SpawnGroundCrater(impactPos + Vector3.up * 0.04f, 1.45f);
            GameFeelDirector.Instance?.SpawnShockwaveRing(impactPos + Vector3.up * 0.12f, new Color(1f, 0.74f, 0.20f, 0.85f), 3.1f, 0.26f, flatGround: true);
            DealRadial360Area(impactPos + Vector3.up * 0.7f, 2.75f, 40f, 52f, new Vector2(7.5f, 8.8f), breaksShield: true, causesBowling: true);
            NotifyCallout(Loc.Get("call_slam"), new Color(1f, 0.76f, 0.22f));
        }

        private void DealMeleeArea(Vector3 center, float radius, float dmg, float poise, Vector2 knockVel, bool breaksShield, bool causesBowling, float shieldDamage = 0f, bool addsStunStack = false)
        {
            int dir = knockVel.x >= 0f ? 1 : -1;
            float heroGroundY = ActiveHero != null ? ActiveHero.transform.position.y : center.y;
            BreakableProp2D.HitPropsNear(new Vector3(center.x, heroGroundY, 0f), radius + 0.35f);

            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                float dx = Mathf.Abs(enemy.transform.position.x - center.x);
                float dy = Mathf.Abs(enemy.transform.position.y - heroGroundY);
                if (dx <= radius && dy <= StreetBounds.LaneDepthHitTolerance)
                {
                    enemy.ApplyLaunchAndHit(dmg, poise, knockVel, breaksShield, startBowling: false, canDetonateNails: false, shieldDamage: shieldDamage, addsStunStack: addsStunStack);
                    hits++;
                }
            }
            RegisterLandedHits(hits, breaksShield || shieldDamage > 0f);
        }

        private void DealRadial360Area(Vector3 center, float radius, float dmg, float poise, Vector2 knockSpeed, bool breaksShield, bool causesBowling, float shieldDamage = 0f, bool addsStunStack = false)
        {
            float heroGroundY = ActiveHero != null ? ActiveHero.transform.position.y : center.y;
            BreakableProp2D.HitPropsNear(new Vector3(center.x, heroGroundY, 0f), radius + 0.35f);

            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                float dx = Mathf.Abs(enemy.transform.position.x - center.x);
                float dy = Mathf.Abs(enemy.transform.position.y - heroGroundY);
                if (dx <= radius && dy <= StreetBounds.LaneWideHitTolerance)
                {
                    int outDir = enemy.transform.position.x >= center.x ? 1 : -1;
                    enemy.ApplyLaunchAndHit(dmg, poise, new Vector2(outDir * Mathf.Abs(knockSpeed.x), knockSpeed.y),
                        breaksShield, startBowling: false, canDetonateNails: false, shieldDamage: shieldDamage, addsStunStack: addsStunStack);
                    hits++;
                }
            }
            RegisterLandedHits(hits, breaksShield || shieldDamage > 0f);
        }

        private void RegisterLandedHits(int hits, bool heavyFeel)
        {
            if (hits <= 0) return;
            ComboHits += hits;
            _hitsTowardAssist += hits;
            while (_hitsTowardAssist >= CombatTuning.HitsPerAssistPoint)
            {
                _hitsTowardAssist -= CombatTuning.HitsPerAssistPoint;
                if (AssistPoints < CombatTuning.MaxAssistPoints)
                    AssistPoints++;
            }
            _comboCounterDecay = 3.5f;
            if (NailAmmo < CombatTuning.NailPistolMaxAmmo)
                NailAmmo = Mathf.Min(CombatTuning.NailPistolMaxAmmo, NailAmmo + 1);

            // V11 Slower purposeful energy buildup (gated by progressive unlocks!)
            int capped = Mathf.Min(hits, 2);
            float traitGain = capped * (heavyFeel ? CombatTuning.TraitPerHeavyHit : CombatTuning.TraitPerNormalHit);
            float ultGain = capped * (heavyFeel ? CombatTuning.UltPerHeavyHit : CombatTuning.UltPerNormalHit);
            if (ActiveHeroId == HeroId.Luo)
                GrantCombatEnergy(luoRage: traitGain, xiaForge: 0f, ultimate: ultGain);
            else
                GrantCombatEnergy(luoRage: 0f, xiaForge: traitGain, ultimate: ultGain);

            // Weapon-specific crisp audio clips!
            SfxId hitSfx = EffectiveWeapon == WeaponId.Wrench
                ? SfxId.WrenchHit
                : (EffectiveWeapon == WeaponId.Hammer ? SfxId.HammerHit : (heavyFeel ? SfxId.HitFleshHeavy : SfxId.HitFleshLight));
            AudioDirector.Instance?.Play(hitSfx);
            float hitstop = _pendingIsFinisher ? 0.095f : (heavyFeel ? CombatTuning.HitstopHeavy : CombatTuning.HitstopLight);
            GameFeelDirector.Instance?.TriggerHitstop(hitstop);
            GameFeelDirector.Instance?.TriggerShake((_pendingIsFinisher || heavyFeel) ? 0.20f : 0.08f, 0.14f);
        }

        private void AddStylePoints(float pts) { }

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
            if (ActiveHero == null || _invulnTimer > 0f) return;

            _invulnTimer = 0.55f;
            bool luoSuperArmor = ActiveHeroId == HeroId.Luo && IsLuoRedHot;
            if (luoSuperArmor)
                amount *= 0.65f; // Red-hot shirtless Luo shrugs off pain with super-armor!

            if (ActiveHeroId == HeroId.Luo)
            {
                LuoHp = Mathf.Max(0f, LuoHp - amount);
            }
            else
            {
                bool protectXia = Chapter1StageDirector.Instance != null && Chapter1StageDirector.Instance.ShouldProtectXiaForPotionLesson;
                float minHp = protectXia ? XiaMaxHp * 0.30f : 0f;
                XiaHp = Mathf.Max(minHp, XiaHp - amount);
            }

            if (!luoSuperArmor)
            {
                ActiveHero.anim?.PlayHurtPose(0.26f);
                ActiveHero.ApplyImpulse(new Vector2(hitDir * 4.2f, 2.2f));
            }
            else
            {
                ActiveHero.anim?.TriggerFlash(new Color(1f, 0.35f, 0.2f), 0.10f);
            }

            AudioDirector.Instance?.Play(SfxId.HeroHurt);
            GameFeelDirector.Instance?.TriggerShake(0.18f, 0.16f);

            if (ActiveHp <= 0f)
            {
                var otherId = ActiveHeroId == HeroId.Luo ? HeroId.Xia : HeroId.Luo;
                float otherHp = otherId == HeroId.Luo ? LuoHp : XiaHp;
                if (PartnerSwapUnlocked && otherHp > 0f)
                {
                    ActivateSingleHero(otherId, ActiveHero.transform.position, ActiveHero.Facing, cancelRelayGhost: true);
                    GrantInvulnerability(0.85f);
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
