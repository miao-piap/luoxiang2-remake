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
    /// Party / formation director: deployed forms, swap rules, HP,
    /// normal combos and form skills. (Weapon switching, red-hot rage,
    /// shoulder cannon, ultimates, parry and chain/relay assists were
    /// cancelled and their dormant code removed in v54.)
    /// </summary>
    public sealed class HeroPartyDirector : MonoBehaviour
    {
        public static HeroPartyDirector Instance { get; private set; }

        public HeroController2D luoHero;
        public HeroController2D xiaHero;
        public HeroController2D zhuoHero;

        [Header("Form Projectile Sprites")]
        public Sprite windBladeProjSprite;
        public Sprite kunaiProjSprite;
        public Sprite shurikenProjSprite;

        // Formation, vitals/progression and attack state live in
        // PartyFormationState / HeroVitalsState / HeroAttackState;
        // skill casting in HeroSkillCaster. This director coordinates
        // scene objects, input, events and presentation, and keeps the
        // public API used by UI/stage code.
        private readonly PartyFormationState _formation = new PartyFormationState();
        private readonly HeroVitalsState _vitals = new HeroVitalsState();
        private readonly HeroAttackState _attack = new HeroAttackState();
        private HeroSkillCaster _skills;
        private HeroSkillCaster Skills => _skills ??= new HeroSkillCaster(this);
        private HeroNormalComboExecutor _combo;
        private HeroNormalComboExecutor Combo => _combo ??= new HeroNormalComboExecutor(this);
        internal HeroAttackState AttackState => _attack;
        internal HeroSkillCaster SkillsInternal => Skills;
        internal HeroProjectileSpawner ProjectilesInternal => Projectiles;

        // PartySlots is the FORMATION only: selectable deployed forms.
        // XiaClassic never occupies a slot (temporary opening form).
        public CharacterFormId[] PartySlots => _formation.Slots;
        public CharacterFormId ActiveFormId
        {
            get => _formation.ActiveFormId;
            private set => _formation.ActiveFormId = value;
        }
        public int ActiveSlotIndex => _formation.ActiveSlotIndex;
        public bool IsXiaClassicBattleAvailable => !TeamUnlocked && !IsXiaWindDeployed;

        public HeroId ActiveHeroId => CharacterFormMeta.GetBaseHero(ActiveFormId);
        public HeroController2D ActiveHero => GetHeroController(ActiveHeroId);

        public HeroController2D GetHeroController(HeroId id)
        {
            if (id == HeroId.Luo) return luoHero;
            if (id == HeroId.Zhuo) return zhuoHero != null ? zhuoHero : xiaHero;
            return xiaHero;
        }

        public float LuoHp { get => _vitals.LuoHp; private set => _vitals.LuoHp = value; }
        public float LuoMaxHp => _vitals.LuoMaxHp;
        public float XiaHp { get => _vitals.XiaHp; private set => _vitals.XiaHp = value; }
        public float XiaMaxHp => _vitals.XiaMaxHp;
        public float ZhuoHp { get => _vitals.ZhuoHp; private set => _vitals.ZhuoHp = value; }
        public float ZhuoMaxHp => _vitals.ZhuoMaxHp;
#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
        public bool IsGodMode { get; set; }
#endif
        public float GetHeroHp(HeroId id) => _vitals.GetHp(id);
        public float GetHeroMaxHp(HeroId id) => _vitals.GetMaxHp(id);
        private void SetHeroHp(HeroId id, float val) => _vitals.SetHp(id, val);

        public float ActiveHp => GetHeroHp(ActiveHeroId);
        public float ActiveMaxHp => GetHeroMaxHp(ActiveHeroId);

        public bool AttackAndDodgeUnlocked { get => _vitals.AttackAndDodgeUnlocked; private set => _vitals.AttackAndDodgeUnlocked = value; }
        public bool PartnerSwapUnlocked { get => _vitals.PartnerSwapUnlocked; private set => _vitals.PartnerSwapUnlocked = value; }
        public bool PotionUnlocked { get => _vitals.PotionUnlocked; private set => _vitals.PotionUnlocked = value; }
        public bool LuoSkillUnlocked { get => _vitals.LuoSkillUnlocked; private set => _vitals.LuoSkillUnlocked = value; }
        public const float LuoSkillCooldownDuration = 5.5f;
        public float LuoSkillCooldownRemaining { get => _vitals.LuoSkillCooldownRemaining; internal set => _vitals.LuoSkillCooldownRemaining = value; }
        public float LuoSkillCooldownRatio => Mathf.Clamp01(LuoSkillCooldownRemaining / LuoSkillCooldownDuration);

        // V27 Magic Crystals, Shop & Xia Weisong Wind Magic
        public int MagicCrystals { get => _vitals.MagicCrystals; private set => _vitals.MagicCrystals = value; }
        public bool ShopUnlocked { get => _vitals.ShopUnlocked; private set => _vitals.ShopUnlocked = value; }
        public bool XiaWindUnlocked { get => _vitals.XiaWindUnlocked; private set => _vitals.XiaWindUnlocked = value; }
        public bool TeamUnlocked { get => _vitals.TeamUnlocked; private set => _vitals.TeamUnlocked = value; }
        public bool ZhuoUnlocked { get => _vitals.ZhuoUnlocked; private set => _vitals.ZhuoUnlocked = value; }
        public bool IsXiaWindDeployed => _formation.IsXiaWindDeployed;
        public bool IsZhuoDeployed => _formation.IsZhuoDeployed;
        // Team setup goal (matches the tutorial copy): Xia Wind + Zhuo deployed.
        public bool HasTeamTutorialGoalMet => IsXiaWindDeployed && IsZhuoDeployed;

        public const float XiaSkillCooldownDuration = 4.5f;
        public float XiaSkillCooldownRemaining { get => _vitals.XiaSkillCooldownRemaining; internal set => _vitals.XiaSkillCooldownRemaining = value; }
        public float XiaSkillCooldownRatio => Mathf.Clamp01(XiaSkillCooldownRemaining / XiaSkillCooldownDuration);

        public const float ZhuoSkillCooldownDuration = 6.0f;
        public float ZhuoSkillCooldownRemaining { get => _vitals.ZhuoSkillCooldownRemaining; internal set => _vitals.ZhuoSkillCooldownRemaining = value; }
        public float ZhuoSkillCooldownRatio => Mathf.Clamp01(ZhuoSkillCooldownRemaining / ZhuoSkillCooldownDuration);
        // Shuriken recast state lives in HeroProjectileSpawner (v51 split).
        public bool IsZhuoShurikenActive => Projectiles.IsZhuoShurikenActive;
        public const float ZhuoRecastWindowDuration = HeroProjectileSpawner.ZhuoRecastWindowDuration;
        public float ZhuoRecastWindowRemaining => Projectiles.ZhuoRecastWindowRemaining;
        public float ZhuoRecastWindowRatio => Projectiles.ZhuoRecastWindowRatio;
        public bool IsZhuoRecastWindowOpen => Projectiles.IsZhuoRecastWindowOpen;

        public bool ActiveHeroHasSkillUnlocked =>
            (ActiveFormId == CharacterFormId.LuoClassic && LuoSkillUnlocked)
            || (ActiveFormId == CharacterFormId.XiaClassic && LuoSkillUnlocked)
            || (ActiveFormId == CharacterFormId.XiaWind && XiaWindUnlocked)
            || (ActiveFormId == CharacterFormId.ZhuoNinja && ZhuoUnlocked);
        public float ActiveHeroSkillCooldownRemaining =>
            ActiveFormId == CharacterFormId.LuoClassic ? LuoSkillCooldownRemaining
                : (ActiveFormId == CharacterFormId.ZhuoNinja ? (IsZhuoShurikenActive ? 0f : ZhuoSkillCooldownRemaining)
                    : XiaSkillCooldownRemaining);
        public float ActiveHeroSkillCooldownRatio =>
            ActiveFormId == CharacterFormId.LuoClassic ? LuoSkillCooldownRatio
                : (ActiveFormId == CharacterFormId.ZhuoNinja ? (IsZhuoShurikenActive ? 0f : ZhuoSkillCooldownRatio)
                    : XiaSkillCooldownRatio);

        public bool IsCastingSkill => Skills.IsCasting;
        public AttackPhase CurrentAttackPhase { get => _attack.Phase; private set => _attack.Phase = value; }
        public int PotionCount { get => _vitals.PotionCount; private set => _vitals.PotionCount = value; }
        public const int StartPotions = HeroVitalsState.StartPotions;
        public int MaxPotions => HeroVitalsState.MaxPotionsValue;
        public float SwapCooldownRemaining { get => _vitals.SwapCooldownRemaining; private set => _vitals.SwapCooldownRemaining = value; }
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
        public float SwapCooldownRatio => Mathf.Clamp01(SwapCooldownRemaining / 0.80f);

        public event Action<string, Color> OnCombatCallout;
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

        private float _invulnTimer;
        // Ailisi: Luo hold-to-charge skill state
        public const float LuoChargeFullSeconds = 1.0f;
        private bool _luoCharging;
        private float _luoChargeTimer;
        private bool _luoChargeFullNotified;

        // Battle voice (Japanese): low-HP line once per dip below 30%, down line
        // briefly suppresses the forced-switch shout so it is not cut off.
        private readonly System.Collections.Generic.HashSet<HeroId> _lowHpVoiced = new System.Collections.Generic.HashSet<HeroId>();
        private float _lastDownVoiceAt = -10f;

        private static string VoiceBase(HeroId id, string kind)
            => $"voice_{(id == HeroId.Luo ? "luo" : id == HeroId.Zhuo ? "zhuo" : "xia")}_{kind}";
        private HeroProjectileSpawner _projectiles;
        private HeroProjectileSpawner Projectiles => _projectiles ??=
            new HeroProjectileSpawner(() => shurikenProjSprite);
        internal bool IsSkillCastRoutineRunning => Skills.IsCasting;
        internal void RaiseZhuoSkillCast() => OnZhuoSkillCast?.Invoke();
        internal void RaiseLuoSkillCast() => OnLuoSkillCast?.Invoke();
        internal void RaiseXiaSkillCast() => OnXiaSkillCast?.Invoke();

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            if (!Application.isMobilePlatform)
                QualitySettings.vSyncCount = 1;
        }

        private void Start()
        {
            ActivateSingleHero(CharacterFormId.XiaClassic, xiaHero != null ? xiaHero.transform.position : Vector3.zero, 1);
        }


        public void ResetForNewRun(Vector3 spawnPos)
        {
            _vitals.ResetForNewRun();
#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
            IsGodMode = false;
#endif
            _formation.ResetToDefault();
            ShieldSwapLockLatched = false;
            StorySwapLocked = false;
            CancelActiveAttack();
            Projectiles.ClearActiveShuriken();
            OnCrystalsChanged?.Invoke(0);
            Skills.StopCasting();
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            zhuoHero?.ResetDashCharges();
            if (zhuoHero != null) zhuoHero.gameObject.SetActive(false);
            xiaHero?.anim?.SetAlternateForm(false);
            ActivateSingleHero(CharacterFormId.XiaClassic, spawnPos, 1);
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
            _vitals.FullHeal();
            PotionCount = MaxPotions;
        }

        public void ResetAllCooldowns()
        {
            _vitals.ResetCooldowns();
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

        public int FindSlotOfForm(CharacterFormId form) => _formation.FindSlotOfForm(form);

        /// <summary>
        /// THE formation interaction (single entry): toggling rules live
        /// in PartyFormationState; here we only apply presentation
        /// (alternate form visual, control switch, party-changed event).
        /// </summary>
        public bool TryToggleFormInParty(CharacterFormId form, out string errorKey, out bool deployed)
        {
            var result = _formation.Toggle(form, IsFormUnlocked);
            errorKey = result.ErrorKey;
            deployed = result.Deployed;
            if (!result.Success) return false;
            if (deployed && CharacterFormMeta.GetBaseHero(form) == HeroId.Xia)
                xiaHero?.anim?.SetAlternateForm(form == CharacterFormId.XiaWind);
            if (result.SwitchTo != CharacterFormId.None)
                SwitchFormInternal(result.SwitchTo, silent: true);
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
            _attack.ComboStep = 0;
            HeroId nextId = CharacterFormMeta.GetBaseHero(form);
            ActivateSingleHero(form, pos, facing);
            if (!silent)
            {
                GrantInvulnerability(0.15f);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                if (Time.time - _lastDownVoiceAt > 1.4f)
                    AudioDirector.Instance?.PlayBattleVoice(VoiceBase(nextId, "switch"), 3);
                Color swapCol = nextId == HeroId.Luo
                    ? new Color(1f, 0.72f, 0.26f, 1f)
                    : (nextId == HeroId.Zhuo ? new Color(1f, 0.30f, 0.42f, 1f) : new Color(0.38f, 0.96f, 0.82f, 1f));
            }
            OnPartyChanged?.Invoke();
        }

        private List<CharacterFormId> BattleForms() => _formation.BattleForms(IsXiaClassicBattleAvailable);

        private CharacterFormId FirstOccupiedForm() => _formation.FirstOccupiedForm();

        // Team setup unlocking retires opening classic from battle. If he
        // is somehow still active then, control passes to a deployed form.
        private void RetireXiaClassicIfActive()
        {
            if (ActiveFormId == CharacterFormId.XiaClassic && !IsXiaClassicBattleAvailable)
                SwitchFormInternal(FirstOccupiedForm(), silent: true);
        }

        private void NormalizePartySlots()
        {
            _formation.Normalize(IsFormUnlocked, IsXiaClassicBattleAvailable);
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
            ActivateSingleHero(form, pos, facing);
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
            GameplayUiEvents.EmitFloatingText(p + Vector3.up * 1.9f, $"+{healAmt}", new Color(0.32f, 0.98f, 0.48f), 32, 0.85f);
            if (ActiveHp > ActiveMaxHp * 0.30f) _lowHpVoiced.Remove(ActiveHeroId);
            AudioDirector.Instance?.PlayBattleVoice(VoiceBase(ActiveHeroId, "heal"));
            OnPotionDrunk?.Invoke();
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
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
#endif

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
            ActivateSingleHero(ActiveFormId, checkpointPos, 1);
        }

        public void RestoreFromSlot(SaveSlotEntry slot)
        {
            if (slot == null) return;
            CancelActiveAttack();
            Projectiles.ClearActiveShuriken();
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
            Skills.StopCasting();
            SwapCooldownRemaining = 0f;
            _invulnTimer = 0.5f;
            luoHero?.ResetDashCharges();
            xiaHero?.ResetDashCharges();
            zhuoHero?.ResetDashCharges();
            ActivateSingleHero(ActiveFormId, new Vector3(slot.heroX, slot.heroY, 0f), 1);
            OnPartyChanged?.Invoke();
        }

        public void GrantInvulnerability(float seconds) => _invulnTimer = Mathf.Max(_invulnTimer, seconds);
        public void NotifyCallout(string text, Color color) => OnCombatCallout?.Invoke(text, color);

        internal void CancelActiveAttackInternal() => CancelActiveAttack();

        private void CancelLuoCharge()
        {
            if (!_luoCharging) return;
            _luoCharging = false;
            _luoChargeTimer = 0f;
            _luoChargeFullNotified = false;
            luoHero?.SetCombatMovementLock(false);
        }

        private void CancelActiveAttack()
        {
            CancelLuoCharge();
            _attack.Cancel();
            ActiveHero?.SetCombatMovementLock(false);
        }

        internal void BeginAttackStateMachineInternal(HeroId heroId, MoveStepSpec step, Color slashColor, bool isFinisher, int comboIdx = 0)
            => BeginAttackStateMachine(heroId, step, slashColor, isFinisher, comboIdx);

        private void BeginAttackStateMachine(HeroId heroId, MoveStepSpec step, Color slashColor, bool isFinisher, int comboIdx = 0)
        {
            AutoSnapMeleeFacing();
            _attack.PendingHeroId = heroId;
            _attack.PendingComboIdx = comboIdx;
            _attack.PendingStep = step;
            _attack.PendingSlashColor = slashColor;
            _attack.PendingIsFinisher = isFinisher;

            float startup = isFinisher ? 0.18f
                : (heroId == HeroId.Luo ? 0.14f : 0.08f);

            CurrentAttackPhase = AttackPhase.Startup;
            _attack.PhaseTimer = startup;
            ActiveHero?.SetCombatMovementLock(true);
            ActiveHero?.anim?.PlayAttackWindup(comboIdx, startup);
        }

        private void TickAttackStateMachine(float dt)
        {
            if (_attack.BufferedAttackTimer > 0f)
                _attack.BufferedAttackTimer -= dt;

            if (CurrentAttackPhase == AttackPhase.None)
                return;

            _attack.PhaseTimer -= dt;
            if (CurrentAttackPhase == AttackPhase.Startup)
            {
                if (_attack.PhaseTimer <= 0f)
                {
                    CurrentAttackPhase = AttackPhase.Active;
                    Combo.ExecuteMoveHitbox(ActiveHero, _attack.PendingHeroId, _attack.PendingStep, _attack.PendingSlashColor);

                    _attack.RecoveryTotalDuration = _attack.PendingIsFinisher
                        ? 0.55f
                        : _attack.PendingStep.Cooldown;
                    _attack.PhaseTimer = _attack.RecoveryTotalDuration;
                    _attack.AttackCooldown = _attack.RecoveryTotalDuration;
                    CurrentAttackPhase = AttackPhase.Recovery;
                }
            }
            else if (CurrentAttackPhase == AttackPhase.Recovery)
            {
                // Keep movement locked for the first 70% of recovery so swings feel committed & deliberate!
                bool stillCommitted = _attack.PhaseTimer > _attack.RecoveryTotalDuration * 0.30f;
                ActiveHero?.SetCombatMovementLock(stillCommitted);

                if (_attack.PhaseTimer <= 0f)
                {
                    CurrentAttackPhase = AttackPhase.None;
                    ActiveHero?.SetCombatMovementLock(false);
                    if (_attack.BufferedAttackTimer > 0f)
                    {
                        _attack.BufferedAttackTimer = 0f;
                        Combo.PerformNormalComboStep();
                    }
                }
            }
        }

        private void Update()
        {
            var input = InputIntentSource.Instance;
            float dt = Time.deltaTime;

            if (ShieldFightSwapRuleActive && ActiveHeroId == HeroId.Luo) ShieldSwapLockLatched = true;
            _vitals.TickCooldowns(dt, Time.unscaledDeltaTime);
            if (Projectiles.TickZhuoRecast(dt, Time.unscaledDeltaTime))
                ZhuoSkillCooldownRemaining = ZhuoSkillCooldownDuration;
            _attack.TickTimers(dt);
            if (_invulnTimer > 0f) _invulnTimer -= dt;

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
                else if (ActiveFormId == CharacterFormId.XiaClassic) Skills.TryCastXiaFistSkill();
                else if (ActiveFormId == CharacterFormId.XiaWind) Skills.TryCastXiaWindSkill();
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
                if (TryExecuteSwap())
                    CancelActiveAttack();
            }

            if (input.DashPressed && !IsCastingSkill)
                CancelActiveAttack();

            TickAttackStateMachine(dt);

            if (!IsCastingSkill && AttackAndDodgeUnlocked)
            {
                if (input.AttackPressed)
                {
                    if (CurrentAttackPhase == AttackPhase.None && _attack.AttackCooldown <= 0f && _attack.ComboCommitLock <= 0f)
                        Combo.PerformNormalComboStep();
                    else if (CurrentAttackPhase == AttackPhase.Recovery && _attack.PhaseTimer <= 0.14f)
                        _attack.BufferedAttackTimer = 0.14f;
                }
            }
        }

        public void FreezeHeroForTutorial()
        {
            CancelActiveAttack();
            ActiveHero?.StopMotionInstant();
        }

        private void ActivateSingleHero(CharacterFormId form, Vector3 pos, int facing)
        {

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

        public bool TryExecuteSwap()
        {
            if (!PartnerSwapUnlocked || IsSwapLocked || SwapCooldownRemaining > 0f || ActiveHero == null) return false;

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
            if (nextForm == CharacterFormId.None) return false;

            SwapCooldownRemaining = 0.65f;
            SwitchFormInternal(nextForm, silent: false);
            return true;
        }

        internal void AutoSnapMeleeFacingInternal() => AutoSnapMeleeFacing();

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

        private bool BeginLuoCharge()
        {
            if (!LuoSkillUnlocked || ActiveHeroId != HeroId.Luo || ActiveHero == null) return false;
            if (LuoSkillCooldownRemaining > 0f || Skills.IsCasting || _luoCharging) return false;
            CancelActiveAttack();
            _luoCharging = true;
            _luoChargeTimer = 0f;
            _luoChargeFullNotified = false;
            ActiveHero.SetCombatMovementLock(true);
            ActiveHero.anim?.PlayChargePose(0.30f);
            AudioDirector.Instance?.Play(SfxId.HammerCharge, 0f, ActiveHero.transform.position.x);
            return true;
        }

        private void TickLuoCharge(float dt)
        {
            if (luoHero == null || ActiveFormId != CharacterFormId.LuoClassic || !luoHero.gameObject.activeInHierarchy)
            {
                CancelLuoCharge();
                return;
            }
            _luoChargeTimer += dt;
            luoHero.SetCombatMovementLock(true);
            luoHero.anim?.PlayChargePose(0.12f);
            if (!_luoChargeFullNotified && _luoChargeTimer >= LuoChargeFullSeconds)
            {
                _luoChargeFullNotified = true;
                luoHero.anim?.TriggerFlash(new Color(1f, 0.85f, 0.35f), 0.16f);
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
            Skills.CastLuoAoeSkill(charged);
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

        public bool TryCastXiaFistSkill() => Skills.TryCastXiaFistSkill();
        public bool TryCastXiaWindSkill() => Skills.TryCastXiaWindSkill();
        public bool TryCastOrRecastZhuoSkill() => Projectiles.TryCastOrRecastZhuoSkill(this);

        internal void DealMeleeAreaInternal(Vector3 center, float radius, float dmg, float poise, Vector2 knockVel,
            bool breaksShield, float shieldDamage = 0f, bool addsStunStack = false,
            bool applyWindAmp = false, bool applyBleed = false, bool normalAttack = false)
            => DealMeleeArea(center, radius, dmg, poise, knockVel, breaksShield, shieldDamage,
                addsStunStack, applyWindAmp, applyBleed, normalAttack);

        private void DealMeleeArea(Vector3 center, float radius, float dmg, float poise, Vector2 knockVel,
            bool breaksShield, float shieldDamage = 0f, bool addsStunStack = false,
            bool applyWindAmp = false, bool applyBleed = false, bool normalAttack = false)
        {
            float heroGroundY = ActiveHero != null ? ActiveHero.transform.position.y : center.y;
            HeroHitResolver.DealMeleeArea(center, radius, dmg, poise, knockVel, breaksShield,
                shieldDamage, addsStunStack, applyWindAmp, applyBleed, normalAttack,
                heroGroundY, ActiveFormHitColor, RegisterLandedHits);
        }

        internal void DealRadial360AreaInternal(Vector3 center, float radius, float dmg, float poise, Vector2 knockSpeed,
            bool breaksShield, float shieldDamage = 0f, bool addsStunStack = false,
            float instantStunSeconds = 0f, bool normalAttack = false)
            => DealRadial360Area(center, radius, dmg, poise, knockSpeed, breaksShield, shieldDamage,
                addsStunStack, instantStunSeconds, normalAttack);

        private void DealRadial360Area(Vector3 center, float radius, float dmg, float poise, Vector2 knockSpeed, bool breaksShield, float shieldDamage = 0f, bool addsStunStack = false, float instantStunSeconds = 0f, bool normalAttack = false)
        {
            float heroGroundY = ActiveHero != null ? ActiveHero.transform.position.y : center.y;
            HeroHitResolver.DealRadial360Area(center, radius, dmg, poise, knockSpeed, breaksShield,
                shieldDamage, addsStunStack, instantStunSeconds, normalAttack,
                heroGroundY, ActiveFormHitColor, RegisterLandedHits);
        }

        internal void RegisterLandedHitsInternal(int hits, bool heavyFeel) =>
            RegisterLandedHits(hits, heavyFeel);

        internal void RegisterLandedHitsInternal2(int hits, bool heavyFeel, bool normalAttack = false) =>
            RegisterLandedHits(hits, heavyFeel, normalAttack);

        private void RegisterLandedHits(int hits, bool heavyFeel, bool normalAttack = false)
        {
            if (hits <= 0) return;

            // Hero-specific studio hit audio profiles!
            SfxId hitSfx = ActiveFormId == CharacterFormId.LuoClassic
                ? SfxId.HammerHit
                : (ActiveFormId == CharacterFormId.ZhuoNinja
                        ? SfxId.SwordHit
                        : (heavyFeel ? SfxId.HitFleshHeavy : SfxId.HitFleshLight));
            if (normalAttack)
            {
                // v17: one medium-tier bundle per landed normal hit (game-feel skill).
                AudioDirector.Instance?.Play(hitSfx,
                    GameFeelDirector.NormalHitPitchOffset(ActiveFormId, _attack.PendingIsFinisher),
                    ActiveHero != null ? ActiveHero.transform.position.x : float.NaN);
                GameFeelDirector.Instance?.PlayNormalHitFeedback(ActiveFormId, _attack.PendingIsFinisher);
            }
            else
            {
                AudioDirector.Instance?.Play(hitSfx, 0f, ActiveHero != null ? ActiveHero.transform.position.x : float.NaN);
                float hitstop = _attack.PendingIsFinisher ? 0.095f : (heavyFeel ? CombatTuning.HitstopHeavy : CombatTuning.HitstopLight);
                GameFeelDirector.Instance?.TriggerHitstop(hitstop);
                GameFeelDirector.Instance?.TriggerShake((_attack.PendingIsFinisher || heavyFeel) ? 0.20f : 0.08f, 0.14f);
            }
        }

        public void ApplyHeroDamage(float amount, int hitDir, bool unblockable)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
            if (ActiveHero == null || _invulnTimer > 0f || IsGodMode) return;
#else
            if (ActiveHero == null || _invulnTimer > 0f) return;
#endif

            _invulnTimer = 0.55f;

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

            ActiveHero.anim?.PlayHurtPose(0.26f);
            ActiveHero.ApplyImpulse(new Vector2(hitDir * 4.2f, 2.2f));

            AudioDirector.Instance?.Play(SfxId.HeroHurt);
            GameFeelDirector.Instance?.TriggerShake(0.18f, 0.16f);

            if (ActiveHp > 0f && ActiveHp <= ActiveMaxHp * 0.30f && _lowHpVoiced.Add(ActiveHeroId))
                AudioDirector.Instance?.PlayBattleVoice(VoiceBase(ActiveHeroId, "lowhp"), 3);

            if (ActiveHp <= 0f)
            {
                CancelLuoCharge();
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

        public void HealBothHeroes(float amount) => _vitals.HealAlive(amount);
    }
}
