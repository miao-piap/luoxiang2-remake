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
        public HeroController2D zhuoHero;

        [Header("Weapon & Trait Sprites")]
        public Sprite hammerSprite;
        public Sprite wrenchSprite;
        public Sprite pistolSprite;
        public Sprite nailProjSprite;
        public Sprite runeBoltSprite;

        [Header("V28 Form Projectile Sprites")]
        public Sprite windBladeProjSprite;
        public Sprite kunaiProjSprite;
        public Sprite shurikenProjSprite;

        // PartySlots is the FORMATION only: selectable forms the player has
        // deployed (same base HeroId at most once). XiaClassic is NOT a
        // formation form: he is the temporary opening battle form (no magic
        // crystal = fists only), so he never occupies a slot and never
        // appears in team UI or any roster list. He exists only as
        // ActiveFormId / a battle-roster entry until team setup unlocks,
        // after which Xia can only fight as the manually deployed XiaWind.
        // Buying wind magic only makes XiaWind a selectable card; it does
        // NOT deploy him. Default formation: Luo deployed, Xia/Zhuo slots
        // empty, player manually deploys wind + Zhuo in the tutorial.
        // Form selectability is defined in one place: IsFormUnlocked
        // (classic never, wind after purchase, others normal).
        public readonly CharacterFormId[] PartySlots = new CharacterFormId[3]
        {
            CharacterFormId.None,
            CharacterFormId.LuoClassic,
            CharacterFormId.None
        };
        public CharacterFormId ActiveFormId { get; private set; } = CharacterFormId.XiaClassic;
        // -1 while the active form is not deployed (opening XiaClassic).
        public int ActiveSlotIndex => FindSlotOfForm(ActiveFormId);
        public bool IsXiaClassicBattleAvailable => !TeamUnlocked && !IsXiaWindDeployed;

        public HeroId ActiveHeroId => CharacterFormMeta.GetBaseHero(ActiveFormId);
        public HeroController2D ActiveHero => GetHeroController(ActiveHeroId);
        public HeroController2D StandbyHero => ActiveHeroId == HeroId.Luo ? xiaHero : luoHero;

        public HeroController2D GetHeroController(HeroId id)
        {
            if (id == HeroId.Luo) return luoHero;
            if (id == HeroId.Zhuo) return zhuoHero != null ? zhuoHero : xiaHero;
            return xiaHero;
        }

        public float LuoHp { get; private set; } = 220f;
        public float LuoMaxHp => 220f;
        public float XiaHp { get; private set; } = 180f;
        public float XiaMaxHp => 180f;
        public float ZhuoHp { get; private set; } = 190f;
        public float ZhuoMaxHp => 190f;
        public bool IsGodMode { get; set; }

        public float GetHeroHp(HeroId id) => id == HeroId.Luo ? LuoHp : (id == HeroId.Zhuo ? ZhuoHp : XiaHp);
        public float GetHeroMaxHp(HeroId id) => id == HeroId.Luo ? LuoMaxHp : (id == HeroId.Zhuo ? ZhuoMaxHp : XiaMaxHp);
        private void SetHeroHp(HeroId id, float val)
        {
            if (id == HeroId.Luo) LuoHp = Mathf.Clamp(val, 0f, LuoMaxHp);
            else if (id == HeroId.Zhuo) ZhuoHp = Mathf.Clamp(val, 0f, ZhuoMaxHp);
            else XiaHp = Mathf.Clamp(val, 0f, XiaMaxHp);
        }

        public float ActiveHp => GetHeroHp(ActiveHeroId);
        public float ActiveMaxHp => GetHeroMaxHp(ActiveHeroId);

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
        public bool TeamUnlocked { get; private set; }
        public bool ZhuoUnlocked { get; private set; }
        public bool IsXiaWindDeployed => ArrayContainsForm(CharacterFormId.XiaWind);
        public bool IsZhuoDeployed => ArrayContainsForm(CharacterFormId.ZhuoNinja);
        // Team setup goal (matches the tutorial copy): Xia Wind + Zhuo deployed.
        public bool HasTeamTutorialGoalMet => IsXiaWindDeployed && IsZhuoDeployed;

        public const float XiaSkillCooldownDuration = 4.5f;
        public float XiaSkillCooldownRemaining { get; private set; }
        public float XiaSkillCooldownRatio => Mathf.Clamp01(XiaSkillCooldownRemaining / XiaSkillCooldownDuration);

        public const float ZhuoSkillCooldownDuration = 6.0f;
        public float ZhuoSkillCooldownRemaining { get; private set; }
        public float ZhuoSkillCooldownRatio => Mathf.Clamp01(ZhuoSkillCooldownRemaining / ZhuoSkillCooldownDuration);
        public bool IsZhuoShurikenActive => _activeZhuoShuriken != null;
        // Zhuo stage-2 (blink recast) window: opens on stage-1 throw, lasts 3s.
        // Cooldown only starts after stage 2 is cast OR the window expires.
        public const float ZhuoRecastWindowDuration = 3.0f;
        public float ZhuoRecastWindowRemaining { get; private set; }
        public float ZhuoRecastWindowRatio => Mathf.Clamp01(ZhuoRecastWindowRemaining / ZhuoRecastWindowDuration);
        public bool IsZhuoRecastWindowOpen => _activeZhuoShuriken != null && ZhuoRecastWindowRemaining > 0f;

        public bool ActiveHeroHasSkillUnlocked =>
            (ActiveFormId == CharacterFormId.LuoClassic && LuoSkillUnlocked)
            || (ActiveFormId == CharacterFormId.XiaClassic && LuoSkillUnlocked)
            || (ActiveFormId == CharacterFormId.XiaWind && XiaWindUnlocked)
            || (ActiveFormId == CharacterFormId.ZhuoNinja && ZhuoUnlocked);
        public float ActiveHeroSkillCooldownRemaining =>
            ActiveFormId == CharacterFormId.LuoClassic ? LuoSkillCooldownRemaining
                : (ActiveFormId == CharacterFormId.ZhuoNinja ? (_activeZhuoShuriken != null ? 0f : ZhuoSkillCooldownRemaining)
                    : XiaSkillCooldownRemaining);
        public float ActiveHeroSkillCooldownRatio =>
            ActiveFormId == CharacterFormId.LuoClassic ? LuoSkillCooldownRatio
                : (ActiveFormId == CharacterFormId.ZhuoNinja ? (_activeZhuoShuriken != null ? 0f : ZhuoSkillCooldownRatio)
                    : XiaSkillCooldownRatio);

        private bool ArrayContainsForm(CharacterFormId f)
        {
            for (int i = 0; i < 3; i++)
                if (PartySlots[i] == f) return true;
            return false;
        }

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
        // Story lock: after entering the village gate, before team setup is done.
        public bool StorySwapLocked { get; private set; }
        // Shield-guard story rule: tutorial guides swapping TO Luo (hammer breaks shield);
        // once on Luo the swap lock LATCHES and stays until team setup is completed
        // (same line as: shield fight -> enter gate -> ambush/shop -> team setup -> unlock).
        public bool ShieldFightSwapRuleActive { get; private set; }
        public bool ShieldSwapLockLatched { get; private set; }
        public bool ShieldFightSwapLocked => ShieldSwapLockLatched;
        public bool IsSwapLocked => StorySwapLocked || ShieldFightSwapLocked;
        public void SetStorySwapLocked(bool locked) => StorySwapLocked = locked;
        public void NotifyTeamSetupCompleted() => ShieldSwapLockLatched = false;
        public void SetShieldFightSwapRule(bool active)
        {
            if (ShieldFightSwapRuleActive == active) return;
            ShieldFightSwapRuleActive = active;
            if (active && ActiveHeroId == HeroId.Luo) ShieldSwapLockLatched = true;
        }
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
        public event Action OnZhuoSkillCast;
        public event Action OnPartyChanged;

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
        private int _pendingComboIdx;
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
        // Ailisi: Luo hold-to-charge skill state
        public const float LuoChargeFullSeconds = 1.0f;
        private bool _luoCharging;
        private float _luoChargeTimer;
        private float _luoChargeFxTimer;
        private bool _luoChargeFullNotified;
        public bool IsChargingLuoSkill => _luoCharging;

        // Battle voice (Japanese): low-HP line once per dip below 30%, down line
        // briefly suppresses the forced-switch shout so it is not cut off.
        private readonly System.Collections.Generic.HashSet<HeroId> _lowHpVoiced = new System.Collections.Generic.HashSet<HeroId>();
        private float _lastDownVoiceAt = -10f;

        private static string VoiceBase(HeroId id, string kind)
            => $"voice_{(id == HeroId.Luo ? "luo" : id == HeroId.Zhuo ? "zhuo" : "xia")}_{kind}";
        public float LuoChargeRatio => Mathf.Clamp01(_luoChargeTimer / LuoChargeFullSeconds);
        private ZhuoShuriken2D _activeZhuoShuriken;
        private float _zhuoRecastLockTimer;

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
            ActivateSingleHero(CharacterFormId.XiaClassic, xiaHero != null ? xiaHero.transform.position : Vector3.zero, 1, cancelRelayGhost: true);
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
            ZhuoHp = ZhuoMaxHp;
            IsGodMode = false;
            PartySlots[0] = CharacterFormId.None;
            PartySlots[1] = CharacterFormId.LuoClassic;
            PartySlots[2] = CharacterFormId.None;
            ActiveFormId = CharacterFormId.XiaClassic;
            AssistPoints = 0;
            _hitsTowardAssist = 0;
            SwapCooldownRemaining = 0f;
            ShieldSwapLockLatched = false;
            StorySwapLocked = false;
            DualRelayCooldownRemaining = 0f;
            ChainWindowRemaining = 0f;
            CancelActiveAttack();
            if (_activeZhuoShuriken != null) { Destroy(_activeZhuoShuriken.gameObject); _activeZhuoShuriken = null; }
            _zhuoRecastLockTimer = 0f;
            ZhuoRecastWindowRemaining = 0f;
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
            TeamUnlocked = false;
            ZhuoUnlocked = false;
            XiaSkillCooldownRemaining = 0f;
            ZhuoSkillCooldownRemaining = 0f;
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
            zhuoHero?.ResetDashCharges();
            if (zhuoHero != null) zhuoHero.gameObject.SetActive(false);
            xiaHero?.anim?.SetAlternateForm(false);
            ActivateSingleHero(CharacterFormId.XiaClassic, spawnPos, 1, cancelRelayGhost: true);
            RefreshHeldWeaponVisuals();
            OnPartyChanged?.Invoke();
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

        public void UnlockZhuoAndTeam()
        {
            ZhuoUnlocked = true;
            TeamUnlocked = true;
            RetireXiaClassicIfActive();
            OnPartyChanged?.Invoke();
        }

        public void FullHealAllHeroes()
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            ZhuoHp = ZhuoMaxHp;
            PotionCount = MaxPotions;
        }

        public void ResetAllCooldowns()
        {
            LuoSkillCooldownRemaining = 0f;
            XiaSkillCooldownRemaining = 0f;
            ZhuoSkillCooldownRemaining = 0f;
            SwapCooldownRemaining = 0f;
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            zhuoHero?.ResetDashCharges();
        }

        public bool IsFormUnlocked(CharacterFormId form)
        {
            switch (form)
            {
                case CharacterFormId.LuoClassic: return true;
                // THE form-selectability rule (single definition, used by the
                // team cards and TryToggleFormInParty alike): XiaClassic is a
                // temporary opening form (no magic crystal = fists only) and
                // is NEVER selectable or listed; XiaWind becomes selectable
                // once wind magic is bought; other forms unlock normally.
                case CharacterFormId.XiaClassic: return false;
                case CharacterFormId.XiaWind: return XiaWindUnlocked;
                case CharacterFormId.ZhuoNinja: return ZhuoUnlocked;
                default: return false;
            }
        }

        public int FindSlotOfForm(CharacterFormId form)
        {
            for (int i = 0; i < 3; i++)
                if (PartySlots[i] == form) return i;
            return -1;
        }

        /// <summary>
        /// THE formation interaction (single entry, v16): clicking a form
        /// card toggles it. Not deployed -> fills the first empty slot
        /// (same-hero other form replaces its slot; full party prompts to
        /// remove someone first). Deployed -> removed, freeing its slot.
        /// No slot preselection step.
        /// </summary>
        public bool TryToggleFormInParty(CharacterFormId form, out string errorKey, out bool deployed)
        {
            errorKey = "";
            deployed = false;
            if (!IsFormUnlocked(form))
            {
                errorKey = "team_locked";
                return false;
            }

            int deployedAt = FindSlotOfForm(form);
            if (deployedAt >= 0)
            {
                int otherOccupied = -1;
                for (int i = 0; i < 3; i++)
                    if (i != deployedAt && PartySlots[i] != CharacterFormId.None) { otherOccupied = i; break; }
                if (otherOccupied < 0)
                {
                    errorKey = "team_err_last_hero";
                    return false;
                }
                PartySlots[deployedAt] = CharacterFormId.None;
                if (ActiveFormId == form)
                    SwitchFormInternal(PartySlots[otherOccupied], silent: true);
                OnPartyChanged?.Invoke();
                return true;
            }

            HeroId targetHero = CharacterFormMeta.GetBaseHero(form);
            int slotIdx = -1;
            for (int i = 0; i < 3; i++)
            {
                if (PartySlots[i] != CharacterFormId.None
                    && CharacterFormMeta.GetBaseHero(PartySlots[i]) == targetHero)
                { slotIdx = i; break; } // same hero: replace that form in place
            }
            if (slotIdx < 0)
                for (int i = 0; i < 3; i++)
                    if (PartySlots[i] == CharacterFormId.None) { slotIdx = i; break; }
            if (slotIdx < 0)
            {
                // Party full: prompt to remove someone first, never auto-kick.
                errorKey = "team_err_same_name";
                return false;
            }

            CharacterFormId prevForm = PartySlots[slotIdx];
            PartySlots[slotIdx] = form;
            if (targetHero == HeroId.Xia)
                xiaHero?.anim?.SetAlternateForm(form == CharacterFormId.XiaWind);
            // Replacing the active form's slot, or manually deploying wind
            // while opening-classic Xia is fighting, moves control to the
            // newly deployed form. Deploying anyone else changes nothing.
            if (ActiveFormId == prevForm
                || (ActiveFormId == CharacterFormId.XiaClassic && form == CharacterFormId.XiaWind))
                SwitchFormInternal(form, silent: true);
            deployed = true;
            OnPartyChanged?.Invoke();
            return true;
        }

        public bool TrySwitchToSlot(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= 3 || slotIdx == ActiveSlotIndex) return false;
            CharacterFormId targetForm = PartySlots[slotIdx];
            if (targetForm == CharacterFormId.None) return false;
            HeroId targetHero = CharacterFormMeta.GetBaseHero(targetForm);
            if (IsSwapLocked || GetHeroHp(targetHero) <= 0f || SwapCooldownRemaining > 0f || IsCastingSkill) return false;

            SwapCooldownRemaining = 0.65f;
            SwitchFormInternal(targetForm, silent: false);
            return true;
        }

        private void SwitchFormInternal(CharacterFormId form, bool silent)
        {
            if (form == CharacterFormId.None) return;
            var prevHero = ActiveHero;
            Vector3 pos = prevHero != null ? prevHero.transform.position : new Vector3(4.2f, StreetBounds.DefaultLaneY, 0f);
            int facing = prevHero != null ? prevHero.Facing : 1;

            CancelActiveAttack();
            _comboStep = 0;
            HeroId nextId = CharacterFormMeta.GetBaseHero(form);
            ActivateSingleHero(form, pos, facing, cancelRelayGhost: true);
            if (!silent)
            {
                GrantInvulnerability(0.15f);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                if (Time.time - _lastDownVoiceAt > 1.4f)
                    AudioDirector.Instance?.PlayBattleVoice(VoiceBase(nextId, "switch"), 3);
                Color swapCol = nextId == HeroId.Luo
                    ? new Color(1f, 0.72f, 0.26f, 1f)
                    : (nextId == HeroId.Zhuo ? new Color(1f, 0.30f, 0.42f, 1f) : new Color(0.38f, 0.96f, 0.82f, 1f));
                GameFeelDirector.Instance?.SpawnSwapFlash(pos, swapCol, prevHero != null && prevHero.anim != null ? prevHero.anim.bodyRenderer : null);
            }
            OnPartyChanged?.Invoke();
        }

        // The battle roster: deployed formation forms, plus opening
        // XiaClassic while he is still the temporary battle form. Classic
        // is never in PartySlots, so team UI / HUD lists never show him.
        private List<CharacterFormId> BattleForms()
        {
            var forms = new List<CharacterFormId>();
            if (IsXiaClassicBattleAvailable) forms.Add(CharacterFormId.XiaClassic);
            for (int i = 0; i < 3; i++)
                if (PartySlots[i] != CharacterFormId.None) forms.Add(PartySlots[i]);
            return forms;
        }

        private CharacterFormId FirstOccupiedForm()
        {
            for (int i = 0; i < 3; i++)
                if (PartySlots[i] != CharacterFormId.None) return PartySlots[i];
            return CharacterFormId.LuoClassic;
        }

        // Team setup unlocking retires opening classic from battle. If he
        // is somehow still active then, control passes to a deployed form.
        private void RetireXiaClassicIfActive()
        {
            if (ActiveFormId == CharacterFormId.XiaClassic && !IsXiaClassicBattleAvailable)
                SwitchFormInternal(FirstOccupiedForm(), silent: true);
        }

        // Formation normalization (save restore / migration): a slot may
        // only hold a selectable form (IsFormUnlocked), each hero once.
        // Anything else -- XiaClassic from old saves, wind before purchase,
        // duplicates -- becomes an empty slot. Empty formation falls back
        // to the default (Luo deployed). Active form is reconciled last:
        // classic only while battle-available, otherwise a deployed form.
        private void NormalizePartySlots()
        {
            var seenHeroes = new HashSet<HeroId>();
            for (int i = 0; i < 3; i++)
            {
                CharacterFormId f = PartySlots[i];
                if (f == CharacterFormId.None) continue;
                if (!IsFormUnlocked(f) || !seenHeroes.Add(CharacterFormMeta.GetBaseHero(f)))
                    PartySlots[i] = CharacterFormId.None;
            }
            if (PartySlots[0] == CharacterFormId.None
                && PartySlots[1] == CharacterFormId.None
                && PartySlots[2] == CharacterFormId.None)
                PartySlots[1] = CharacterFormId.LuoClassic;

            if (ActiveFormId == CharacterFormId.XiaClassic)
            {
                if (!IsXiaClassicBattleAvailable)
                    ActiveFormId = FirstOccupiedForm();
            }
            else if (FindSlotOfForm(ActiveFormId) < 0)
            {
                ActiveFormId = FirstOccupiedForm();
            }
            xiaHero?.anim?.SetAlternateForm(ActiveFormId == CharacterFormId.XiaWind);
        }

        public bool TryPurchaseXiaWind()
        {
            if (XiaWindUnlocked || MagicCrystals < 100) return false;
            MagicCrystals -= 100;
            // Unlock only: XiaWind becomes a selectable card. He is NOT
            // deployed; the player deploys him manually in team setup.
            XiaWindUnlocked = true;
            OnPartyChanged?.Invoke();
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
            CharacterFormId form = CharacterFormId.None;
            for (int i = 0; i < 3; i++)
                if (PartySlots[i] != CharacterFormId.None
                    && CharacterFormMeta.GetBaseHero(PartySlots[i]) == targetId)
                { form = PartySlots[i]; break; }
            if (form == CharacterFormId.None)
                form = targetId == HeroId.Luo ? CharacterFormId.LuoClassic
                    : targetId == HeroId.Zhuo ? CharacterFormId.ZhuoNinja
                    : IsXiaClassicBattleAvailable ? CharacterFormId.XiaClassic
                    : CharacterFormId.XiaWind;
            Vector3 pos = ActiveHero != null ? ActiveHero.transform.position : Vector3.zero;
            int facing = ActiveHero != null ? ActiveHero.Facing : 1;
            CancelActiveAttack();
            ActivateSingleHero(form, pos, facing, cancelRelayGhost: true);
            OnPartyChanged?.Invoke();
        }

        public bool TryDrinkPotion()
        {
            if (!PotionUnlocked || PotionCount <= 0 || ActiveHero == null) return false;
            if (ActiveHp >= ActiveMaxHp - 0.5f) return false;

            int healAmt = Mathf.RoundToInt(ActiveMaxHp * 0.40f);
            SetHeroHp(ActiveHeroId, ActiveHp + healAmt);

            PotionCount--;
            AudioDirector.Instance?.Play(SfxId.PotionDrink, 0f, ActiveHero.transform.position.x);
            Vector3 p = ActiveHero.transform.position;
            GameFeelDirector.Instance?.SpawnHealBurst(p);
            GameplayUiEvents.EmitFloatingText(p + Vector3.up * 1.9f, $"+{healAmt}", new Color(0.32f, 0.98f, 0.48f), 32, 0.85f);
            if (ActiveHp > ActiveMaxHp * 0.30f) _lowHpVoiced.Remove(ActiveHeroId);
            AudioDirector.Instance?.PlayBattleVoice(VoiceBase(ActiveHeroId, "heal"));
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
            ZhuoUnlocked = true;
            TeamUnlocked = true;
            RetireXiaClassicIfActive();
            OnPartyChanged?.Invoke();
        }

        public void RespawnAtCheckpoint(Vector3 checkpointPos)
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            ZhuoHp = ZhuoMaxHp;
            PotionCount = StartPotions;
            _invulnTimer = 1.0f;
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            zhuoHero?.ResetDashCharges();
            ActivateSingleHero(ActiveFormId, checkpointPos, 1, cancelRelayGhost: true);
        }

        public void RestoreFromSlot(SaveSlotEntry slot)
        {
            if (slot == null) return;
            CancelActiveAttack();
            if (_activeZhuoShuriken != null) { Destroy(_activeZhuoShuriken.gameObject); _activeZhuoShuriken = null; }
            ZhuoRecastWindowRemaining = 0f;
            LuoHp = Mathf.Clamp(slot.luoHp > 0f ? slot.luoHp : LuoMaxHp, 1f, LuoMaxHp);
            XiaHp = Mathf.Clamp(slot.xiaHp > 0f ? slot.xiaHp : XiaMaxHp, 1f, XiaMaxHp);
            ZhuoHp = Mathf.Clamp(slot.zhuoHp > 0f ? slot.zhuoHp : ZhuoMaxHp, 1f, ZhuoMaxHp);
            PotionCount = Mathf.Clamp(slot.potionCount, 0, MaxPotions);
            AttackAndDodgeUnlocked = slot.attackUnlocked;
            PotionUnlocked = slot.potionUnlocked;
            PartnerSwapUnlocked = slot.swapUnlocked;
            LuoSkillUnlocked = slot.luoSkillUnlocked;
            LuoSkillCooldownRemaining = 0f;
            MagicCrystals = Mathf.Max(0, slot.magicCrystals);
            ShopUnlocked = slot.shopUnlocked;
            XiaWindUnlocked = slot.xiaWindUnlocked;
            TeamUnlocked = slot.teamUnlocked;
            ZhuoUnlocked = slot.zhuoUnlocked;
            XiaSkillCooldownRemaining = 0f;
            ZhuoSkillCooldownRemaining = 0f;

            PartySlots[0] = Enum.IsDefined(typeof(CharacterFormId), slot.partySlot0) ? (CharacterFormId)slot.partySlot0 : CharacterFormId.None;
            PartySlots[1] = Enum.IsDefined(typeof(CharacterFormId), slot.partySlot1) ? (CharacterFormId)slot.partySlot1 : CharacterFormId.None;
            PartySlots[2] = Enum.IsDefined(typeof(CharacterFormId), slot.partySlot2) ? (CharacterFormId)slot.partySlot2 : CharacterFormId.None;
            // Intended active form from the saved hero (one form per hero,
            // except Xia: wind only if deployed, else opening classic).
            // NormalizePartySlots then migrates old saves (classic in a
            // slot -> empty slot) and reconciles the active form.
            HeroId savedHero = Enum.IsDefined(typeof(HeroId), slot.activeHeroId)
                ? (HeroId)slot.activeHeroId : HeroId.Xia;
            ActiveFormId = savedHero == HeroId.Luo ? CharacterFormId.LuoClassic
                : savedHero == HeroId.Zhuo ? CharacterFormId.ZhuoNinja
                : IsXiaWindDeployed ? CharacterFormId.XiaWind
                : CharacterFormId.XiaClassic;
            NormalizePartySlots();

            OnCrystalsChanged?.Invoke(MagicCrystals);
            if (_skillCastRoutine != null) { StopCoroutine(_skillCastRoutine); _skillCastRoutine = null; }
            SwapCooldownRemaining = 0f;
            _invulnTimer = 0.5f;
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            zhuoHero?.ResetDashCharges();
            ActivateSingleHero(ActiveFormId, new Vector3(slot.heroX, slot.heroY, 0f), 1, cancelRelayGhost: true);
            RefreshHeldWeaponVisuals();
            OnPartyChanged?.Invoke();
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

        private void BeginAttackStateMachine(HeroId heroId, MoveStepSpec step, Color slashColor, bool isSignature, bool isFinisher, int comboIdx = 0)
        {
            AutoSnapMeleeFacing();
            _pendingHeroId = heroId;
            _pendingComboIdx = comboIdx;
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
            ActiveHero?.anim?.PlayAttackWindup(comboIdx, startup, step.Style);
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

            if (ShieldFightSwapRuleActive && ActiveHeroId == HeroId.Luo) ShieldSwapLockLatched = true;
            if (SwapCooldownRemaining > 0f) SwapCooldownRemaining = Mathf.Max(0f, SwapCooldownRemaining - Time.unscaledDeltaTime);
            if (LuoSkillCooldownRemaining > 0f) LuoSkillCooldownRemaining = Mathf.Max(0f, LuoSkillCooldownRemaining - dt);
            if (XiaSkillCooldownRemaining > 0f) XiaSkillCooldownRemaining = Mathf.Max(0f, XiaSkillCooldownRemaining - dt);
            if (ZhuoSkillCooldownRemaining > 0f) ZhuoSkillCooldownRemaining = Mathf.Max(0f, ZhuoSkillCooldownRemaining - dt);
            if (_zhuoRecastLockTimer > 0f) _zhuoRecastLockTimer = Mathf.Max(0f, _zhuoRecastLockTimer - Time.unscaledDeltaTime);
            if (ZhuoRecastWindowRemaining > 0f)
            {
                ZhuoRecastWindowRemaining = Mathf.Max(0f, ZhuoRecastWindowRemaining - dt);
                if (ZhuoRecastWindowRemaining <= 0f && _activeZhuoShuriken != null)
                {
                    // Window expired without stage 2: shuriken fades, cooldown starts now.
                    Destroy(_activeZhuoShuriken.gameObject);
                    _activeZhuoShuriken = null;
                    ZhuoSkillCooldownRemaining = ZhuoSkillCooldownDuration;
                }
            }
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

            // Ailisi: Luo skill is hold-to-charge (keyboard E / touch skill pad), release to slam
            if (_luoCharging)
            {
                TickLuoCharge(dt);
                if (!input.SkillHeld)
                    ReleaseLuoCharge();
            }
            else if (input.SkillPressed && !IsCastingSkill)
            {
                if (ActiveFormId == CharacterFormId.LuoClassic) BeginLuoCharge();
                else if (ActiveFormId == CharacterFormId.XiaClassic) TryCastXiaFistSkill();
                else if (ActiveFormId == CharacterFormId.XiaWind) TryCastXiaWindSkill();
                else if (ActiveFormId == CharacterFormId.ZhuoNinja) TryCastOrRecastZhuoSkill();
            }

            if (PartnerSwapUnlocked && !IsCastingSkill)
            {
                if (input.Slot1Pressed) TrySwitchToSlot(0);
                else if (input.Slot2Pressed) TrySwitchToSlot(1);
                else if (input.Slot3Pressed) TrySwitchToSlot(2);
            }

            if (input.SwapPressed && IsSwapLocked && PartnerSwapUnlocked)
                NotifyCallout(Loc.Get(ShieldFightSwapLocked ? "call_swap_used_shield" : "call_swap_locked_story"),
                    new Color(0.95f, 0.62f, 0.40f));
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
            zhuoHero?.anim?.SetWeaponContext(HeroId.Zhuo, WeaponId.None, null, 0.40f, 0f, 0f, Vector2.zero);
        }

        private void ActivateSingleHero(CharacterFormId form, Vector3 pos, int facing, bool cancelRelayGhost)
        {
            if (cancelRelayGhost && _relayGhostRoutine != null)
            {
                StopCoroutine(_relayGhostRoutine);
                _relayGhostRoutine = null;
            }

            ActiveFormId = form;
            HeroId nextId = CharacterFormMeta.GetBaseHero(form);
            if (nextId == HeroId.Xia)
                xiaHero?.anim?.SetAlternateForm(form == CharacterFormId.XiaWind);

            var active = GetHeroController(nextId);
            HeroController2D[] all = { luoHero, xiaHero, zhuoHero };
            foreach (var h in all)
            {
                if (h == null || h == active) continue;
                ResetHeroRendererAlpha(h);
                h.gameObject.SetActive(false);
            }

            if (active != null)
            {
                ResetHeroRendererAlpha(active);
                active.TeleportTo(pos);
                active.gameObject.SetActive(true);
                active.anim?.SetFacing(facing);
            }
            RefreshHeldWeaponVisuals();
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
            if (!PartnerSwapUnlocked || IsSwapLocked || SwapCooldownRemaining > 0f || ActiveHero == null) return SwapActionKind.None;

            // Cycle the battle roster (deployed forms + opening classic
            // while battle-available) to the next alive form.
            var forms = BattleForms();
            int cur = forms.IndexOf(ActiveFormId);
            CharacterFormId nextForm = CharacterFormId.None;
            for (int offset = 1; offset <= forms.Count; offset++)
            {
                CharacterFormId f = forms[(cur + offset) % forms.Count];
                if (f != ActiveFormId && GetHeroHp(CharacterFormMeta.GetBaseHero(f)) > 0f)
                {
                    nextForm = f;
                    break;
                }
            }
            if (nextForm == CharacterFormId.None) return SwapActionKind.None;

            SwapCooldownRemaining = 0.65f;
            SwitchFormInternal(nextForm, silent: false);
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

        public bool TryCastLuoAoeSkill() => CastLuoAoeSkill(charged: false);

        private bool BeginLuoCharge()
        {
            if (!LuoSkillUnlocked || ActiveHeroId != HeroId.Luo || ActiveHero == null) return false;
            if (LuoSkillCooldownRemaining > 0f || _skillCastRoutine != null || _luoCharging) return false;
            CancelActiveAttack();
            _luoCharging = true;
            _luoChargeTimer = 0f;
            _luoChargeFxTimer = 0f;
            _luoChargeFullNotified = false;
            ActiveHero.SetCombatMovementLock(true);
            ActiveHero.anim?.PlayChargePose(0.30f);
            AudioDirector.Instance?.Play(SfxId.HammerCharge, 0f, ActiveHero.transform.position.x);
            return true;
        }

        private void TickLuoCharge(float dt)
        {
            if (luoHero == null) { _luoCharging = false; return; }
            _luoChargeTimer += dt;
            luoHero.SetCombatMovementLock(true);
            luoHero.anim?.PlayChargePose(0.12f);
            _luoChargeFxTimer -= dt;
            float ratio = LuoChargeRatio;
            if (_luoChargeFxTimer <= 0f)
            {
                _luoChargeFxTimer = Mathf.Lerp(0.16f, 0.07f, ratio);
                GameFeelDirector.Instance?.SpawnLuoChargeAura(luoHero.transform.position, ratio);
                GameFeelDirector.Instance?.EmitDustPuff(luoHero.transform.position + Vector3.up * 0.08f,
                    2 + Mathf.RoundToInt(ratio * 4f), new Color(0.76f, 0.66f, 0.52f, 0.55f));
                GameFeelDirector.Instance?.EmitFlameEmbers(luoHero.transform.position + Vector3.up * 1.35f,
                    new Color(1f, 0.62f, 0.20f, 0.90f), 2 + Mathf.RoundToInt(ratio * 5f));
                if (ratio > 0.45f)
                    GameFeelDirector.Instance?.SpawnShockwaveRing(luoHero.transform.position + Vector3.up * 0.10f,
                        new Color(1f, 0.72f, 0.22f, 0.55f), 1.2f + ratio * 1.6f, 0.22f, flatGround: true);
            }
            if (!_luoChargeFullNotified && _luoChargeTimer >= LuoChargeFullSeconds)
            {
                _luoChargeFullNotified = true;
                luoHero.anim?.TriggerFlash(new Color(1f, 0.85f, 0.35f), 0.16f);
                GameFeelDirector.Instance?.SpawnHitImpact(luoHero.transform.position + Vector3.up * 1.55f,
                    luoHero.Facing, new Color(1f, 0.80f, 0.28f, 1f), isHeavy: true, isCrit: true);
                GameFeelDirector.Instance?.TriggerShake(0.16f, 0.16f);
                AudioDirector.Instance?.Play(SfxId.HammerHit, 0.16f, luoHero.transform.position.x);
                NotifyCallout(Loc.IsZh ? "蓄力完成！" : "FULLY CHARGED!", new Color(1f, 0.82f, 0.30f));
            }
        }

        private void ReleaseLuoCharge()
        {
            bool charged = _luoChargeTimer >= LuoChargeFullSeconds;
            _luoCharging = false;
            _luoChargeTimer = 0f;
            luoHero?.SetCombatMovementLock(false);
            CastLuoAoeSkill(charged);
        }

        private bool CastLuoAoeSkill(bool charged)
        {
            if (!LuoSkillUnlocked || ActiveHeroId != HeroId.Luo || ActiveHero == null) return false;
            if (LuoSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;
            CancelActiveAttack();
            LuoSkillCooldownRemaining = LuoSkillCooldownDuration;
            if (charged) AudioDirector.Instance?.PlayBattleVoice("voice_luo_skill_full");
            else AudioDirector.Instance?.PlayBattleVoice("voice_luo_skill", 2);
            OnLuoSkillCast?.Invoke();
            _skillCastRoutine = StartCoroutine(RunLuoAoeSkillRoutine(charged));
            return true;
        }

        private IEnumerator RunLuoAoeSkillRoutine(bool charged = false)
        {
            var actor = luoHero;
            if (actor == null) { _skillCastRoutine = null; yield break; }

            actor.SetCombatMovementLock(true);
            GrantInvulnerability(0.50f);
            actor.anim?.PlaySkillClip(0.66f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.SwingHeavy, -0.10f, actor.transform.position.x);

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
                GameFeelDirector.Instance?.SpawnLuoSkillQuake(impactPos, charged ? 2.25f : 1.72f);
                GameFeelDirector.Instance?.TriggerShake(charged ? 0.52f : 0.34f, charged ? 0.32f : 0.24f);
                if (charged) GameFeelDirector.Instance?.TriggerHitstop(0.09f);
                AudioDirector.Instance?.Play(charged ? SfxId.HammerFullRelease : SfxId.HammerHit, charged ? 0f : -0.06f, impactPos.x);
                // Ailisi: fully charged = 118 dmg (was 68) + instant 2.6s stun on normal foes
                DealRadial360Area(impactPos + Vector3.up * 0.6f, charged ? 5.6f : 4.9f,
                    charged ? 118f : 68f, charged ? 80f : 55f,
                    charged ? new Vector2(6.0f, 2.2f) : new Vector2(4.4f, 1.6f),
                    breaksShield: false, causesBowling: false,
                    shieldDamage: charged ? 90f : 60f, addsStunStack: !charged,
                    instantStunSeconds: charged ? 2.6f : 0f);
            }

            yield return new WaitForSeconds(0.28f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }


        // Ailisi: each form owns its hit-impact color (no shared yellow/blue for everyone).
        private Color ActiveFormHitColor => ActiveFormId switch
        {
            CharacterFormId.LuoClassic => new Color(1f, 0.52f, 0.16f, 1f),   // hammer orange-red
            CharacterFormId.XiaClassic => new Color(1f, 0.74f, 0.28f, 1f),   // fist amber
            CharacterFormId.XiaWind => new Color(0.32f, 0.96f, 0.78f, 1f),   // wind teal
            CharacterFormId.ZhuoNinja => new Color(1f, 0.28f, 0.36f, 1f),    // blade crimson
            _ => new Color(1f, 0.78f, 0.30f, 1f)
        };

        // Xia CLASSIC skill = heavy fist shockwave. No magic crystal = no wind magic.
        public bool TryCastXiaFistSkill()
        {
            if (!LuoSkillUnlocked || ActiveFormId != CharacterFormId.XiaClassic || xiaHero == null) return false;
            if (XiaSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;
            CancelActiveAttack();
            XiaSkillCooldownRemaining = XiaSkillCooldownDuration;
            AudioDirector.Instance?.PlayBattleVoice("voice_xia_skill", 3);
            OnXiaSkillCast?.Invoke();
            _skillCastRoutine = StartCoroutine(RunXiaFistSkillRoutine());
            return true;
        }

        private IEnumerator RunXiaFistSkillRoutine()
        {
            var actor = xiaHero;
            if (actor == null) { _skillCastRoutine = null; yield break; }
            int dir = actor.Facing;
            actor.SetCombatMovementLock(true);
            GrantInvulnerability(0.40f);
            actor.anim?.PlaySkillClip(0.52f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.SwingHeavy, 0f, actor.transform.position.x);
            yield return new WaitForSeconds(0.14f);
            if (actor != null)
            {
                Vector3 fistPos = actor.transform.position + new Vector3(dir * 1.05f, 0.95f, 0f);
                GameFeelDirector.Instance?.SpawnXiaFistImpact(fistPos, dir, 1.9f);
                GameFeelDirector.Instance?.SpawnShockwaveRing(
                    actor.transform.position + new Vector3(dir * 1.6f, 0.12f, 0f),
                    new Color(1f, 0.72f, 0.26f, 0.80f), 2.6f, 0.28f, flatGround: true);
                GameFeelDirector.Instance?.EmitDustPuff(
                    actor.transform.position + new Vector3(dir * 1.5f, 0.10f, 0f), 8,
                    new Color(0.78f, 0.66f, 0.50f, 0.60f));
                GameFeelDirector.Instance?.TriggerShake(0.24f, 0.20f);
                AudioDirector.Instance?.Play(SfxId.HitFleshHeavy, 0f, actor.transform.position.x);
                DealMeleeArea(actor.transform.position + new Vector3(dir * 1.9f, 0.95f, 0f), 2.3f,
                    28f, 30f, new Vector2(dir * 6.5f, 1.6f),
                    breaksShield: false, causesBowling: false, shieldDamage: 24f,
                    addsStunStack: false, applyWindAmp: false, applyBleed: false);
            }
            yield return new WaitForSeconds(0.22f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }

        public bool TryCastXiaWindSkill()
        {
            if (!XiaWindUnlocked || ActiveFormId != CharacterFormId.XiaWind || ActiveHero == null) return false;
            if (XiaSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;

            CancelActiveAttack();
            XiaSkillCooldownRemaining = XiaSkillCooldownDuration;
            AudioDirector.Instance?.PlayBattleVoice("voice_xia_skill", 3);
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
            GrantInvulnerability(0.45f);
            actor.anim?.PlaySkillClip(0.76f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.WindCast, 0f, actor.transform.position.x);

            float t = 0f;
            const float windupDur = 0.12f;
            while (t < windupDur && actor != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windupDur);
                actor.anim?.SetAltitude(Mathf.Sin(u * Mathf.PI) * 0.22f);
                yield return null;
            }
            if (actor != null)
            {
                actor.anim?.SetAltitude(0f);
                Vector3 vortexPos = actor.transform.position + new Vector3(dir * 3.1f, 0f, 0f);
                vortexPos.x = Mathf.Clamp(vortexPos.x, 1.2f, StreetBounds.WorldLength - 1.2f);
                // Ailisi: big tornado gathers foes for 2.4s, low tick damage (support/control).
                // Tornado ticks run independently so Xia is not locked casting for its whole life.
                GameFeelDirector.Instance?.SpawnXiaTornado(vortexPos, 1.55f, 2.4f);
                GameFeelDirector.Instance?.TriggerShake(0.18f, 0.18f);
                AudioDirector.Instance?.Play(SfxId.WindCast, 0.12f, vortexPos.x);
                StartCoroutine(RunXiaTornadoTicksRoutine(vortexPos));
            }

            yield return new WaitForSeconds(0.16f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }

        private IEnumerator RunXiaTornadoTicksRoutine(Vector3 vortexPos)
        {
            for (int pulse = 0; pulse < 5; pulse++)
            {
                BreakableProp2D.HitPropsNear(vortexPos, 4.8f);
                int hits = 0;
                for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    var enemy = EnemyActor2D.ActiveEnemies[i];
                    if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                    float dx = Mathf.Abs(enemy.transform.position.x - vortexPos.x);
                    float dy = Mathf.Abs(enemy.transform.position.y - vortexPos.y);
                    if (dx <= 5.2f && dy <= StreetBounds.LaneWideHitTolerance + 0.55f)
                    {
                        enemy.PullToward(vortexPos, 0.55f);
                        enemy.ApplyLaunchAndHit(6f, 8f, Vector2.zero,
                            breaksShield: false, startBowling: false, canDetonateNails: false,
                            shieldDamage: 4f, addsStunStack: false, applyWindAmp: true, applyBleed: false,
                            hitParticles: GameFeelDirector.NormalHitParticles(CharacterFormId.XiaWind, true));
                        hits++;
                    }
                }
                RegisterLandedHits(hits, heavyFeel: false);
                yield return new WaitForSeconds(0.48f);
            }
        }

        public bool TryCastOrRecastZhuoSkill()
        {
            if (!ZhuoUnlocked || ActiveFormId != CharacterFormId.ZhuoNinja || zhuoHero == null) return false;

            // Stage 2: Second [E] press blinks Zhuo directly to the spinning shuriken!
            if (_activeZhuoShuriken != null)
            {
                if (_zhuoRecastLockTimer > 0f) return false;
                var sh = _activeZhuoShuriken;
                _activeZhuoShuriken = null;
                ZhuoRecastWindowRemaining = 0f;
                ZhuoSkillCooldownRemaining = ZhuoSkillCooldownDuration;
                sh.TriggerTeleportRecast(zhuoHero, out int pathHits, out int aoeHits);
                RegisterLandedHits(pathHits + aoeHits, heavyFeel: true);
                OnZhuoSkillCast?.Invoke();
                return true;
            }

            // Stage 1: Throw spinning giant shuriken forward applying Bleed
            if (ZhuoSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;
            CancelActiveAttack();
            int dir = zhuoHero.Facing;
            zhuoHero.anim?.PlaySkillClip(0.36f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.ShurikenThrow, 0f, zhuoHero.transform.position.x);

            var go = new GameObject("ZhuoShuriken");
            go.transform.position = zhuoHero.transform.position + new Vector3(dir * 0.9f, 0.88f, 0f);
            go.transform.localScale = Vector3.one * 0.0762f; // v29: shuriken content diameter 0.38u (499px @100PPU), body brightened steel
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shurikenProjSprite != null ? shurikenProjSprite : Texture2DSpriteCache.WhiteSquare;
            sr.sortingOrder = SortingOrder.Projectiles + 2;

            var shur = go.AddComponent<ZhuoShuriken2D>();
            shur.direction = dir;
            _activeZhuoShuriken = shur;
            _zhuoRecastLockTimer = 0.14f;
            ZhuoRecastWindowRemaining = ZhuoRecastWindowDuration;
            AudioDirector.Instance?.PlayBattleVoice("voice_zhuo_skill", 3);
            OnZhuoSkillCast?.Invoke();
            return true;
        }

        private void SpawnHeroMagicProj(HeroController2D actor, Sprite spr, float speed, float spreadDeg,
            float damage, float shieldDmg, float maxDist, int pierce, Color tint, Color impactCol,
            bool applyWindAmp, bool applyBleed, float scale = 0.65f, float spin = 0f)
        {
            if (actor == null) return;
            int dir = actor.Facing;
            var go = new GameObject(applyWindAmp ? "XiaWindBlade" : "ZhuoKunai");
            go.transform.position = actor.transform.position + new Vector3(dir * 0.82f, 1.05f, 0f);
            go.transform.localScale = new Vector3(dir * scale, scale, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, spreadDeg * dir);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr != null ? spr : Texture2DSpriteCache.WhiteSquare;
            sr.sortingOrder = SortingOrder.Projectiles + 1;

            float rad = spreadDeg * Mathf.Deg2Rad;
            var proj = go.AddComponent<HeroMagicProjectile2D>();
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
        }

        private IEnumerator RunXiaMiniTornadoRoutine(Vector3 torPos, float damage)
        {
            for (int pulse = 0; pulse < 2; pulse++)
            {
                BreakableProp2D.HitPropsNear(torPos, 3.2f);
                int hits = 0;
                for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    var enemy = EnemyActor2D.ActiveEnemies[i];
                    if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                    float dx = Mathf.Abs(enemy.transform.position.x - torPos.x);
                    float dy = Mathf.Abs(enemy.transform.position.y - torPos.y);
                    if (dx <= 3.4f && dy <= StreetBounds.LaneWideHitTolerance + 0.4f)
                    {
                        enemy.PullToward(torPos, 0.45f);
                        enemy.ApplyLaunchAndHit(pulse == 0 ? damage : damage * 0.4f, 8f,
                            new Vector2(0f, 0.8f), breaksShield: false, startBowling: false,
                            canDetonateNails: false, shieldDamage: 4f, addsStunStack: false,
                            applyWindAmp: true, applyBleed: false);
                        hits++;
                    }
                }
                RegisterLandedHits(hits, heavyFeel: pulse == 0, normalAttack: true);
                yield return new WaitForSeconds(0.45f);
            }
        }

        private void PerformNormalComboStep()
        {
            // Ailisi: Xia Weisong SUPPORT. Slow deliberate combo, low damage.
            // No magic crystal (classic) = bare fists only, NO wind.
            // Wind form (after buying magic) = wind gust + mini tornado.
            if ((ActiveFormId == CharacterFormId.XiaClassic || ActiveFormId == CharacterFormId.XiaWind) && xiaHero != null)
            {
                AutoSnapMeleeFacing();
                bool windForm = ActiveFormId == CharacterFormId.XiaWind;
                int stepIdx = _comboStep % 3;
                _comboStep = (stepIdx + 1) % 3;
                _pendingIsFinisher = stepIdx == 2;
                _comboResetTimer = 1.25f;
                int dir = xiaHero.Facing;
                Color mint = new Color(0.32f, 0.96f, 0.78f);
                AudioDirector.Instance?.Play(windForm ? SfxId.WindCast : SfxId.SwingLight,
                    0.04f * stepIdx, xiaHero.transform.position.x);
                if (stepIdx == 2)
                {
                    _attackCooldown = 0.60f;
                    xiaHero.anim?.PlayAttackClip(2, 0.48f);
                    if (windForm)
                    {
                        Vector3 torPos = xiaHero.transform.position + new Vector3(dir * 3.0f, 0f, 0f);
                        torPos.x = Mathf.Clamp(torPos.x, 1.2f, StreetBounds.WorldLength - 1.2f);
                        GameFeelDirector.Instance?.SpawnXiaTornado(torPos, 0.85f, 0.95f);
                        StartCoroutine(RunXiaMiniTornadoRoutine(torPos, 14f));
                    }
                    else
                    {
                        // Classic 3rd hit: heavy straight punch + knockback (no wind).
                        xiaHero.ApplyCombatLunge(new Vector2(dir * 2.2f, 0f), 0.18f);
                        DealMeleeArea(xiaHero.transform.position + new Vector3(dir * 1.45f, 0.95f, 0f), 1.75f,
                            13f, 12f, new Vector2(dir * 4.2f, 0.8f),
                            breaksShield: false, causesBowling: false, shieldDamage: 6f,
                            addsStunStack: false, applyWindAmp: false, applyBleed: false, normalAttack: true);
                    }
                }
                else
                {
                    _attackCooldown = stepIdx == 0 ? 0.44f : 0.46f;
                    xiaHero.anim?.PlayAttackClip(stepIdx, 0.36f);
                    xiaHero.ApplyCombatLunge(new Vector2(dir * 1.6f, 0f), 0.16f);
                    if (windForm)
                    {
                        SpawnHeroMagicProj(xiaHero, windBladeProjSprite, 15.5f, 0f,
                            stepIdx == 0 ? 9f : 10f, 4f, 9.2f, 2, Color.white, mint, true, false, 0.30f);
                    }
                    else
                    {
                        Vector3 atkCenter = xiaHero.transform.position + new Vector3(dir * 1.35f, 0.95f, 0f);
                        DealMeleeArea(atkCenter, 1.60f, stepIdx == 0 ? 8f : 9f, stepIdx == 0 ? 6f : 7f,
                            new Vector2(dir * (stepIdx == 0 ? 2.2f : 2.6f), 0.4f),
                            breaksShield: false, causesBowling: false, shieldDamage: 0f,
                            addsStunStack: false, applyWindAmp: false, applyBleed: false, normalAttack: true);
                    }
                }
                return;
            }

            // V28 Zhuo Jiabin · Ninja: Hit 1-2 melee blade slash, HIT 3 throws Kunai fan (all Bleed!)
            if (ActiveFormId == CharacterFormId.ZhuoNinja && zhuoHero != null)
            {
                AutoSnapMeleeFacing();
                int stepIdx = _comboStep % 3;
                _comboStep = (stepIdx + 1) % 3;
                _pendingIsFinisher = stepIdx == 2;
                _comboResetTimer = 1.05f;
                int dir = zhuoHero.Facing;
                Color crim = new Color(1f, 0.28f, 0.34f);

                if (stepIdx == 2)
                {
                    _attackCooldown = 0.42f;
                    zhuoHero.anim?.PlayAttackClip(2, 0.40f);
                    AudioDirector.Instance?.Play(SfxId.BladeSlash, 0.08f, zhuoHero.transform.position.x);
                    // v21-sample: step 3 keeps the original blue-silver kunai + trail (no extra layer).
                    GameFeelDirector.Instance?.SpawnNormalAttackVfx(CharacterFormId.ZhuoNinja, 2, zhuoHero.transform.position, dir);
                    SpawnHeroMagicProj(zhuoHero, kunaiProjSprite, 21f, -8f, 18f, 6f, 8.8f, 1, Color.white, crim, false, true, 0.22f);
                    SpawnHeroMagicProj(zhuoHero, kunaiProjSprite, 22f, 0f, 22f, 8f, 9.2f, 2, Color.white, crim, false, true, 0.26f);
                    SpawnHeroMagicProj(zhuoHero, kunaiProjSprite, 21f, 8f, 18f, 6f, 8.8f, 1, Color.white, crim, false, true, 0.22f);
                }
                else
                {
                    _attackCooldown = 0.30f;
                    zhuoHero.anim?.PlayAttackClip(stepIdx, 0.30f); // v29: clip = arc = cooldown 300ms
                    zhuoHero.ApplyCombatLunge(new Vector2(dir * 5.4f, 0f), 0.16f);
                    AudioDirector.Instance?.Play(SfxId.BladeSlash, 0.04f * stepIdx, zhuoHero.transform.position.x);
                    Vector3 atkCenter = zhuoHero.transform.position + new Vector3(dir * 1.20f, 1.0f, 0f);
                    // v21-sample: wide ink-arc sequence (down on step 1, up on step 2),
                    // behind the character, peak synced to this hit frame.
                    GameFeelDirector.Instance?.SpawnNormalAttackVfx(CharacterFormId.ZhuoNinja, stepIdx, zhuoHero.transform.position, dir);
                    DealMeleeArea(atkCenter, 1.85f, stepIdx == 0 ? 26f : 30f, 20f,
                        new Vector2(dir * 3.0f, 0.5f), breaksShield: false, causesBowling: false, shieldDamage: 10f,
                        addsStunStack: false, applyWindAmp: false, applyBleed: true, normalAttack: true);
                }
                return;
            }

            var ms = CombatCatalog.GetMoveset(ActiveHeroId, EffectiveWeapon, false);
            int len = ms.NormalCombo.Length;
            int curComboIdx = _comboStep % len;
            var step = ms.NormalCombo[curComboIdx];
            bool isFinisher = curComboIdx == len - 1;
            _comboResetTimer = 1.0f;
            _comboStep = (curComboIdx + 1) % len;
            BeginAttackStateMachine(ActiveHeroId, step, ms.SlashColor, isSignature: false, isFinisher: isFinisher, comboIdx: curComboIdx);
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

            if (isBonusRelay)
                actor.anim?.PlayAttackClip(0, Mathf.Max(0.20f, step.Cooldown * 0.9f), step.Style);
            else
                actor.anim?.PlayAttackStrike(_pendingComboIdx, Mathf.Max(0.20f, step.Cooldown * 0.9f), step.Style);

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

            Vector3 heroPos = actor.transform.position;
            AudioDirector.Instance?.Play(heroId == HeroId.Luo || step.BreaksShield ? SfxId.SwingHeavy : SfxId.SwingLight, 0f, heroPos.x);

            // v31: Luo hammer arc VFX at the strike frame (peak synced
            // to the hitbox below, truncated at enemy contact).
            if (heroId == HeroId.Luo && EffectiveWeapon == WeaponId.Hammer)
            {
                int luoStep = step.Style == AttackMotionStyle.UppercutLaunch ? 1
                    : step.Style == AttackMotionStyle.OverheadSmash ? 2 : 0;
                GameFeelDirector.Instance?.SpawnNormalAttackVfx(
                    CharacterFormId.LuoClassic, luoStep, heroPos, dir);
            }

            bool addsStun = (heroId == HeroId.Luo && EffectiveWeapon == WeaponId.Hammer);
            float effectiveReach = step.Reach + (heroId == HeroId.Xia && ActiveFormId == CharacterFormId.XiaWind ? 0.35f : 0f);
            switch (step.Style)
            {
                case AttackMotionStyle.Whirlwind360:
                    DealRadial360Area(heroPos + Vector3.up * 0.95f, effectiveReach, finalDmg, finalPoise, step.KnockVelocity, step.BreaksShield, false, step.ShieldDamage, addsStun, normalAttack: true);
                    break;

                case AttackMotionStyle.HookPull:
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 0.95f, 0f), effectiveReach * 0.62f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun, normalAttack: true);
                    break;

                case AttackMotionStyle.OverheadSmash:
                    // v32: baked flame removed from atk3 frame; ground
                    // debris/embers at the impact point remain.
                    if (heroId == HeroId.Luo)
                    {
                        GameFeelDirector.Instance?.EmitRockDebris(heroPos + new Vector3(dir * 1.25f, 0.12f, 0f), 7);
                        GameFeelDirector.Instance?.EmitFlameEmbers(heroPos + new Vector3(dir * 1.25f, 0.24f, 0f), new Color(1f, 0.56f, 0.18f, 0.92f), 6);
                    }
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 0.85f, 0f), effectiveReach * 0.78f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun, normalAttack: true);
                    break;

                case AttackMotionStyle.UppercutLaunch:
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 1.05f, 0f), effectiveReach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun, normalAttack: true);
                    break;

                default:
                    // Normal-attack trail is the arc VFX spawned above
                    // (v32: baked frame trails removed).
                    DealMeleeArea(heroPos + new Vector3(dir * (effectiveReach * 0.58f), 0.95f, 0f), effectiveReach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false, step.ShieldDamage, addsStun, normalAttack: true);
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

        private void DealMeleeArea(Vector3 center, float radius, float dmg, float poise, Vector2 knockVel,
            bool breaksShield, bool causesBowling, float shieldDamage = 0f, bool addsStunStack = false,
            bool applyWindAmp = false, bool applyBleed = false, bool normalAttack = false)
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
                    enemy.ApplyLaunchAndHit(dmg, poise, knockVel, breaksShield, startBowling: false, canDetonateNails: false,
                        shieldDamage: shieldDamage, addsStunStack: addsStunStack, applyWindAmp: applyWindAmp, applyBleed: applyBleed,
                        hitColor: ActiveFormHitColor,
                        hitParticles: normalAttack ? GameFeelDirector.NormalHitParticles(ActiveFormId, _pendingIsFinisher) : 0);
                    hits++;
                }
            }
            RegisterLandedHits(hits, breaksShield || shieldDamage > 0f, normalAttack);
        }

        private void DealRadial360Area(Vector3 center, float radius, float dmg, float poise, Vector2 knockSpeed, bool breaksShield, bool causesBowling, float shieldDamage = 0f, bool addsStunStack = false, float instantStunSeconds = 0f, bool normalAttack = false)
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
                        breaksShield, startBowling: false, canDetonateNails: false, shieldDamage: shieldDamage, addsStunStack: addsStunStack,
                        hitColor: ActiveFormHitColor,
                        hitParticles: normalAttack ? GameFeelDirector.NormalHitParticles(ActiveFormId, _pendingIsFinisher) : 0);
                    if (instantStunSeconds > 0f) enemy.ApplyInstantStun(instantStunSeconds);
                    hits++;
                }
            }
            RegisterLandedHits(hits, breaksShield || shieldDamage > 0f, normalAttack);
        }

        private void RegisterLandedHits(int hits, bool heavyFeel, bool normalAttack = false)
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

            // V32 Hero-specific studio hit audio profiles!
            SfxId hitSfx = ActiveFormId == CharacterFormId.LuoClassic
                ? SfxId.HammerHit
                : (ActiveFormId == CharacterFormId.ZhuoNinja
                        ? SfxId.SwordHit
                        : (EffectiveWeapon == WeaponId.Wrench
                            ? SfxId.WrenchHit
                            : (heavyFeel ? SfxId.HitFleshHeavy : SfxId.HitFleshLight)));
            if (normalAttack)
            {
                // v17: one medium-tier bundle per landed normal hit (game-feel skill).
                AudioDirector.Instance?.Play(hitSfx,
                    GameFeelDirector.NormalHitPitchOffset(ActiveFormId, _pendingIsFinisher),
                    ActiveHero != null ? ActiveHero.transform.position.x : float.NaN);
                GameFeelDirector.Instance?.PlayNormalHitFeedback(ActiveFormId, _pendingIsFinisher);
            }
            else
            {
                AudioDirector.Instance?.Play(hitSfx, 0f, ActiveHero != null ? ActiveHero.transform.position.x : float.NaN);
                float hitstop = _pendingIsFinisher ? 0.095f : (heavyFeel ? CombatTuning.HitstopHeavy : CombatTuning.HitstopLight);
                GameFeelDirector.Instance?.TriggerHitstop(hitstop);
                GameFeelDirector.Instance?.TriggerShake((_pendingIsFinisher || heavyFeel) ? 0.20f : 0.08f, 0.14f);
            }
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
            if (ActiveHero == null || _invulnTimer > 0f || IsGodMode) return;

            _invulnTimer = 0.55f;
            bool luoSuperArmor = ActiveHeroId == HeroId.Luo && IsLuoRedHot;
            if (luoSuperArmor)
                amount *= 0.65f;

            if (ActiveHeroId == HeroId.Xia)
            {
                bool protectXia = Chapter1StageDirector.Instance != null && Chapter1StageDirector.Instance.ShouldProtectXiaForPotionLesson;
                float minHp = protectXia ? XiaMaxHp * 0.30f : 0f;
                XiaHp = Mathf.Max(minHp, XiaHp - amount);
            }
            else
            {
                SetHeroHp(ActiveHeroId, ActiveHp - amount);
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

            if (ActiveHp > 0f && ActiveHp <= ActiveMaxHp * 0.30f && _lowHpVoiced.Add(ActiveHeroId))
                AudioDirector.Instance?.PlayBattleVoice(VoiceBase(ActiveHeroId, "lowhp"), 3);

            if (ActiveHp <= 0f)
            {
                _lastDownVoiceAt = Time.time;
                AudioDirector.Instance?.PlayBattleVoice(VoiceBase(ActiveHeroId, "down"));
                CharacterFormId fallbackForm = CharacterFormId.None;
                foreach (CharacterFormId f in BattleForms())
                {
                    if (f != ActiveFormId && GetHeroHp(CharacterFormMeta.GetBaseHero(f)) > 0f)
                    { fallbackForm = f; break; }
                }
                if (PartnerSwapUnlocked && fallbackForm != CharacterFormId.None)
                {
                    SwitchFormInternal(fallbackForm, silent: false);
                    GrantInvulnerability(0.85f);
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
            if (ZhuoHp > 0f) ZhuoHp = Mathf.Min(ZhuoMaxHp, ZhuoHp + amount);
        }
    }
}
