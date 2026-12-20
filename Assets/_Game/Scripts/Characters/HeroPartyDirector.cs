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

        public HeroId ActiveHeroId { get; private set; } = HeroId.Luo;
        public HeroController2D ActiveHero => ActiveHeroId == HeroId.Luo ? luoHero : xiaHero;
        public HeroController2D StandbyHero => ActiveHeroId == HeroId.Luo ? xiaHero : luoHero;

        public float LuoHp { get; private set; } = 220f;
        public float LuoMaxHp => 220f;
        public float XiaHp { get; private set; } = 180f;
        public float XiaMaxHp => 180f;

        public float ActiveHp => ActiveHeroId == HeroId.Luo ? LuoHp : XiaHp;
        public float ActiveMaxHp => ActiveHeroId == HeroId.Luo ? LuoMaxHp : XiaMaxHp;

        public WeaponId CurrentWeapon { get; private set; } = WeaponId.None;
        public WeaponId EffectiveWeapon => (ActiveHeroId == HeroId.Luo && IsLuoRedHot) ? WeaponId.None : CurrentWeapon;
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
        public bool IsUltimateReady => UltimateGauge >= CombatTuning.MaxUltimateGauge;

        public int AssistPoints { get; private set; } = CombatTuning.StartAssistPoints;
        public float SwapCooldownRemaining { get; private set; }
        public float DualRelayCooldownRemaining { get; private set; }
        public float SwapCooldownRatio => Mathf.Clamp01(SwapCooldownRemaining / CombatTuning.SwapCooldown);

        public float ChainWindowRemaining { get; private set; }
        public EnemyActor2D ChainTarget { get; private set; }
        public bool IsChainReady => ChainWindowRemaining > 0f && ChainTarget != null && !ChainTarget.IsDead && !ChainTarget.ChainConsumed;

        public bool IsGoldParryAvailableNearHero
        {
            get
            {
                if (ActiveHero == null || AssistPoints <= 0) return false;
                return FindNearestEnemyInWindow(ActiveHero.transform.position, 4.2f, goldParry: true) != null;
            }
        }

        public int NailAmmo { get; private set; } = CombatTuning.NailPistolMaxAmmo;
        public int ComboHits { get; private set; }
        public float StyleScore { get; private set; }
        public string StyleRank =>
            StyleScore >= 275f ? "SSS" :
            StyleScore >= 205f ? "SS" :
            StyleScore >= 145f ? "S" :
            StyleScore >= 95f  ? "A" :
            StyleScore >= 55f  ? "B" :
            StyleScore >= 25f  ? "C" : "";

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

        public void NotifyGuardBlockedLightHit() => OnGuardBlockedLightHit?.Invoke();

        private int _comboStep;
        private int _consecutiveNormalStyleHits;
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

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            if (!Application.isMobilePlatform)
                QualitySettings.vSyncCount = 1;
        }

        private void Start()
        {
            if (luoHero != null) luoHero.OnMeteorSlamLanded += HandleMeteorSlamImpact;
            SyncFromSave();
            ActivateSingleHero(HeroId.Luo, luoHero != null ? luoHero.transform.position : Vector3.zero, 1, cancelRelayGhost: true);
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
            _hitsTowardAssist = 0;
            SwapCooldownRemaining = 0f;
            DualRelayCooldownRemaining = 0f;
            ChainWindowRemaining = 0f;
            CancelActiveAttack();
            ChainTarget = null;
            ComboHits = 0;
            StyleScore = 0f;
            _consecutiveNormalStyleHits = 0;
            LuoRageGauge = 0f;
            XiaForgeGauge = 0f;
            UltimateGauge = 0f;
            EndLuoRedHot();
            EndXiaOverdrive();
            NailAmmo = CombatTuning.NailPistolMaxAmmo;
            UnlockedWeapons.Clear();
            CurrentWeapon = WeaponId.None;
            ActivateSingleHero(HeroId.Luo, spawnPos, 1, cancelRelayGhost: true);
            RefreshHeldWeaponVisuals();
        }

        public void RespawnAtCheckpoint(Vector3 checkpointPos)
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            _invulnTimer = 1.0f;
            ActivateSingleHero(HeroId.Luo, checkpointPos, 1, cancelRelayGhost: true);
        }

        public void GrantCombatEnergy(float luoRage, float xiaForge, float ultimate)
        {
            if (!IsLuoRedHot && luoRage > 0f)
            {
                LuoRageGauge = Mathf.Min(CombatTuning.MaxTraitGauge, LuoRageGauge + luoRage);
                if (LuoRageGauge >= CombatTuning.MaxTraitGauge && ActiveHeroId == HeroId.Luo)
                    TriggerLuoRedHotShirtlessBurst();
            }

            if (!IsXiaOverdrive && xiaForge > 0f)
            {
                XiaForgeGauge = Mathf.Min(CombatTuning.MaxTraitGauge, XiaForgeGauge + xiaForge);
                if (XiaForgeGauge >= CombatTuning.MaxTraitGauge && ActiveHeroId == HeroId.Xia)
                    TriggerXiaForgeOverdrive();
            }

            if (ultimate > 0f)
                UltimateGauge = Mathf.Min(CombatTuning.MaxUltimateGauge, UltimateGauge + ultimate);
        }

        public void TriggerLuoRedHotShirtlessBurst()
        {
            if (IsLuoRedHot) return;
            LuoRageGauge = 0f;
            _luoRedHotRemaining = CombatTuning.LuoRedHotDuration;
            TotalLuoRedHotBursts++;
            _consecutiveNormalStyleHits = 0;
            AddStylePoints(24f);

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
            _consecutiveNormalStyleHits = 0;
            AddStylePoints(24f);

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

        public bool TryUnleashUltimate()
        {
            if (!IsUltimateReady || ActiveHero == null) return false;
            UltimateGauge = 0f;
            TotalUltimatesUsed++;
            _consecutiveNormalStyleHits = 0;
            AddStylePoints(24f);
            GrantInvulnerability(1.1f);

            if (ActiveHeroId == HeroId.Luo)
            {
                StartCoroutine(LuoEarthshatterUltimateRoutine());
            }
            else
            {
                StartCoroutine(XiaTenThousandNailsUltimateRoutine());
            }
            return true;
        }

        private IEnumerator LuoEarthshatterUltimateRoutine()
        {
            NotifyCallout(Loc.Get("call_luo_ult"), new Color(1f, 0.35f, 0.16f));
            AudioDirector.Instance?.Play(SfxId.ShieldBreak, -0.12f);
            GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
            Camera.main?.GetComponent<ParallaxCameraRig2D>()?.TriggerFocusZoom(-0.42f, 0.65f);
            ActiveHero.anim?.PlayAttackPose(0.65f, useSecondaryPose: true, 110f, -65f, AttackMotionStyle.OverheadSmash);
            GrantCombatEnergy(luoRage: 45f, xiaForge: 0f, ultimate: 0f);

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
            StreetHazard2D.TriggerHazardsNear(center, radius + 0.35f, ActiveHero != null ? ActiveHero.Facing : 1);
            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector3 ec = enemy.transform.position + Vector3.up * 0.95f;
                if (Vector2.Distance(center, ec) <= radius)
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
            GrantCombatEnergy(luoRage: 0f, xiaForge: 45f, ultimate: 0f);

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
            if (dazedEnemy == null || dazedEnemy.IsDead) return;
            ChainTarget = dazedEnemy;
            ChainWindowRemaining = CombatTuning.ChainWindowDuration;
            NotifyCallout(Loc.Get("call_chain_prompt"), new Color(1f, 0.85f, 0.25f));
        }

        public void GrantInvulnerability(float seconds) => _invulnTimer = Mathf.Max(_invulnTimer, seconds);
        public void NotifyCallout(string text, Color color) => OnCombatCallout?.Invoke(text, color);

        public string GetCurrentMovesetBanner()
        {
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, CurrentWeapon, IsLuoRedHot);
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
                : (heroId == HeroId.Luo ? (CurrentWeapon == WeaponId.Hammer ? 0.14f : 0.11f) : 0.08f));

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
                        _consecutiveNormalStyleHits = 0;
                        AddStylePoints(16f);
                        GrantCombatEnergy(_pendingHeroId == HeroId.Luo ? 16f : 0f, _pendingHeroId == HeroId.Xia ? 16f : 0f, 12f);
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
                StyleScore = Mathf.Max(0f, StyleScore - dt * 5.5f);
                if (_comboCounterDecay <= 0f)
                {
                    ComboHits = 0;
                    StyleScore = 0f;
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

            if (ActiveHero == null || (GameFeelDirector.Instance != null && GameFeelDirector.Instance.IsPaused))
                return;

            ActiveHero.TickActiveHero(input, dt);

            if (input == null || !input.ControlsEnabled) return;

            if (input.UltimatePressed)
                TryUnleashUltimate();

            if (input.CycleWeaponPressed)
                CycleUnlockedWeapon();

            if (input.SwapPressed)
            {
                if (TryExecuteSwap() != SwapActionKind.None)
                    CancelActiveAttack();
            }

            if (input.DashPressed)
                CancelActiveAttack();

            TickAttackStateMachine(dt);

            if (!ActiveHero.IsSlamDiving)
            {
                if (input.ChargeSpecialPressed && CurrentAttackPhase == AttackPhase.None && _comboCommitLock <= 0f)
                {
                    PerformHoldSignatureSkill();
                }
                else if (input.AttackPressed)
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
            // Weapon is strictly LOCKED to bare fists while Luo is in Red-Hot Shirtless Berserk Form!
            if (ActiveHeroId == HeroId.Luo && IsLuoRedHot)
            {
                AudioDirector.Instance?.Play(SfxId.UiCancel);
                NotifyCallout(Loc.Get("gauge_luo_active"), new Color(1f, 0.32f, 0.18f));
                return;
            }

            if (UnlockedWeapons.Count == 0) return;
            if (UnlockedWeapons.Count == 1)
                CurrentWeapon = UnlockedWeapons[0];
            else
            {
                int idx = UnlockedWeapons.IndexOf(CurrentWeapon);
                CurrentWeapon = UnlockedWeapons[(idx + 1) % UnlockedWeapons.Count];
            }
            SaveService.SetEquippedWeapon(CurrentWeapon);
            _comboStep = 0;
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

            // Verified against v9_modular_arm_closeups.png & v9_weapon_postures_fullbody.png (2-joint shoulder + wrist rig!)
            float luoScale = CurrentWeapon == WeaponId.Hammer ? 0.56f : (CurrentWeapon == WeaponId.NailPistol ? 0.38f : 0.46f);
            float xiaScale = CurrentWeapon == WeaponId.Hammer ? 0.48f : (CurrentWeapon == WeaponId.NailPistol ? 0.34f : 0.40f);

            float luoArmDeg = 0f, luoWristDeg = 0f;
            float xiaArmDeg = 0f, xiaWristDeg = 0f;

            switch (CurrentWeapon)
            {
                case WeaponId.Wrench:
                    luoArmDeg = -34f; luoWristDeg = 38f;   // Low menacing brawler carry
                    xiaArmDeg = -18f; xiaWristDeg = 42f;   // Nimble mid-forward guard
                    break;
                case WeaponId.Hammer:
                    luoArmDeg = 14f;  luoWristDeg = 32f;   // Heroic shoulder-ready hoist (clear of face!)
                    xiaArmDeg = -46f; xiaWristDeg = 14f;   // Low heavy dwarf drag-carry
                    break;
                case WeaponId.NailPistol:
                    luoArmDeg = -2f;  luoWristDeg = 2f;    // Level straight-arm aim
                    xiaArmDeg = -2f;  xiaWristDeg = 2f;    // Level sharpshooter aim
                    break;
            }

            // CharacterAnimator2D automatically hides modular arm & weapon when Unarmed or Luo's Red-Hot Rage is active!
            luoHero?.anim?.SetWeaponContext(HeroId.Luo, CurrentWeapon, spr, luoScale, luoArmDeg, luoWristDeg, Vector2.zero);
            xiaHero?.anim?.SetWeaponContext(HeroId.Xia, CurrentWeapon, spr, xiaScale, xiaArmDeg, xiaWristDeg, Vector2.zero);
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
                active.transform.position = pos;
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
            var outgoingHero = ActiveHero;
            var outgoingId = ActiveHeroId;
            var standbyId = ActiveHeroId == HeroId.Luo ? HeroId.Xia : HeroId.Luo;
            float standbyHp = standbyId == HeroId.Luo ? LuoHp : XiaHp;
            if (standbyHp <= 0f || outgoingHero == null) return SwapActionKind.None;

            GameFeelDirector.Instance?.ClearGuidedTutorialSlowMo();

            Vector3 pos = outgoingHero.transform.position;
            int facing = outgoingHero.Facing;
            bool wasMidAttack = IsMidAttack;

            // 1. Gold Parry Assist! (Skill reward: refunds Assist Point on perfect parry!)
            EnemyActor2D goldAttacker = FindNearestEnemyInWindow(pos, 4.2f, goldParry: true);
            if (goldAttacker != null && AssistPoints > 0)
            {
                TotalParries++;
                _consecutiveNormalStyleHits = 0;
                AddStylePoints(26f);
                GrantCombatEnergy(luoRage: 28f, xiaForge: 25f, ultimate: 26f);
                SwapCooldownRemaining = 1.20f;
                int dir = goldAttacker.transform.position.x >= pos.x ? 1 : -1;
                Vector3 clashPos = goldAttacker.transform.position + new Vector3(-dir * 1.15f, 0f, 0f);
                clashPos.y = pos.y;

                ActivateSingleHero(standbyId, clashPos, dir, cancelRelayGhost: !wasMidAttack);
                if (wasMidAttack && DualRelayCooldownRemaining <= 0f)
                {
                    DualRelayCooldownRemaining = CombatTuning.DualRelayCooldown;
                    StartDualRelayGhost(outgoingHero, outgoingId, dir);
                }
                GrantInvulnerability(0.50f);
                goldAttacker.OnParriedByHero(dir);

                AudioDirector.Instance?.Play(SfxId.ParryClang, 0.03f);
                GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
                GameFeelDirector.Instance?.TriggerShake(0.30f, 0.24f);
                Camera.main?.GetComponent<ParallaxCameraRig2D>()?.TriggerFocusZoom(-0.28f, 0.30f);
                GameFeelDirector.Instance?.SpawnShockwaveRing(clashPos + Vector3.up * 1.0f, new Color(1f, 0.86f, 0.20f, 1f), 2.8f, 0.26f);
                GameplayUiEvents.EmitFloatingText(clashPos + Vector3.up * 1.85f, Loc.Get("pop_parry"), new Color(1f, 0.88f, 0.22f), 32, 0.72f);
                ExecuteSwapEntryMove(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_parry"), new Color(1f, 0.88f, 0.24f));
                return SwapActionKind.GoldParryAssist;
            }

            // 2. Red Unblockable Dodge-Swap Bullet-Time Assist!
            EnemyActor2D redAttacker = FindNearestEnemyInWindow(pos, 4.2f, goldParry: false);
            if (redAttacker != null)
            {
                _consecutiveNormalStyleHits = 0;
                AddStylePoints(22f);
                GrantCombatEnergy(luoRage: 20f, xiaForge: 24f, ultimate: 22f);
                SwapCooldownRemaining = 1.50f;
                int dir = redAttacker.transform.position.x >= pos.x ? 1 : -1;
                ActivateSingleHero(standbyId, pos + Vector3.right * (-dir * 0.65f), dir, cancelRelayGhost: !wasMidAttack);
                GrantInvulnerability(CombatTuning.RedDodgeInvuln);
                GameFeelDirector.Instance?.TriggerBulletTime(CombatTuning.RedBulletTimeDuration);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                ExecuteSwapEntryMove(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_dodge"), new Color(1f, 0.36f, 0.36f));
                return SwapActionKind.RedDodgeAssist;
            }

            // 3. Dazed Enemy Chain Finisher! (Strictly spends 1 Assist Point; one Chain per Daze!)
            if (IsChainReady && AssistPoints > 0 && !ChainTarget.ChainConsumed)
            {
                var target = ChainTarget;
                target.MarkChainConsumed();
                ChainWindowRemaining = 0f;
                ChainTarget = null;
                AssistPoints--;
                TotalChains++;
                _consecutiveNormalStyleHits = 0;
                AddStylePoints(28f);
                GrantCombatEnergy(luoRage: 24f, xiaForge: 24f, ultimate: 28f);
                SwapCooldownRemaining = CombatTuning.SwapCooldown;

                int dir = target.transform.position.x >= pos.x ? 1 : -1;
                Vector3 strikePos = target.transform.position + new Vector3(-dir * 1.25f, 0f, 0f);
                strikePos.y = pos.y;

                ActivateSingleHero(standbyId, strikePos, dir, cancelRelayGhost: false);
                StartDualRelayGhost(outgoingHero, outgoingId, dir);
                GrantInvulnerability(0.45f);
                ExecuteSwapEntryMove(standbyId, isChain: true);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
                GameFeelDirector.Instance?.TriggerShake(0.26f, 0.22f);
                NotifyCallout(Loc.Get("call_chain"), new Color(1f, 0.78f, 0.22f));
                return SwapActionKind.ChainFinisher;
            }

            // 4. Cooldown gate: cannot spam Tab infinitely!
            if (SwapCooldownRemaining > 0f) return SwapActionKind.None;

            SwapCooldownRemaining = CombatTuning.SwapCooldown;

            // Mid-Attack Dual-Relay Co-op (costs 1 Assist Point + 4.5s Relay CD!)
            if (wasMidAttack && AssistPoints > 0 && DualRelayCooldownRemaining <= 0f)
            {
                AssistPoints--;
                DualRelayCooldownRemaining = CombatTuning.DualRelayCooldown;
                _consecutiveNormalStyleHits = 0;
                AddStylePoints(18f);
                GrantCombatEnergy(luoRage: 12f, xiaForge: 12f, ultimate: 12f);
                ActivateSingleHero(standbyId, pos + Vector3.right * (facing * 0.55f), facing, cancelRelayGhost: false);
                StartDualRelayGhost(outgoingHero, outgoingId, facing);
                GrantInvulnerability(0.25f);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                ExecuteSwapEntryMove(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_relay"), new Color(0.45f, 0.94f, 1f));
                return SwapActionKind.AssistRelayTag;
            }

            // 5. Normal Tag-In Swap (clean character switch, NO free AoE damage nuke!)
            ActivateSingleHero(standbyId, pos, facing, cancelRelayGhost: true);
            GrantInvulnerability(CombatTuning.TagInInvuln);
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

        private void PerformNormalComboStep()
        {
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, CurrentWeapon, ActiveHeroId == HeroId.Luo && IsLuoRedHot);
            int len = ms.NormalCombo.Length;
            var step = ms.NormalCombo[_comboStep % len];
            bool isFinisher = (_comboStep % len) == len - 1;
            _comboResetTimer = 1.0f;
            _comboStep = (_comboStep + 1) % len;
            BeginAttackStateMachine(ActiveHeroId, step, ms.SlashColor, isSignature: false, isFinisher: isFinisher);
        }

        public void PerformHoldSignatureSkill()
        {
            if (CurrentAttackPhase != AttackPhase.None) return;
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, CurrentWeapon, ActiveHeroId == HeroId.Luo && IsLuoRedHot);
            _comboStep = 0;
            BeginAttackStateMachine(ActiveHeroId, ms.HoldSignatureMove, ms.SlashColor, isSignature: true, isFinisher: false);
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
                    AudioDirector.Instance?.Play(SfxId.NailFire);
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

            switch (step.Style)
            {
                case AttackMotionStyle.Whirlwind360:
                    GameFeelDirector.Instance?.SpawnShockwaveRing(heroPos + Vector3.up * 0.9f, slashColor, step.Reach * 1.20f, 0.20f);
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + Vector3.up * 0.95f, dir, slashColor, 1.75f, 0f, isHeavy: true, isSpin: true);
                    DealRadial360Area(heroPos + Vector3.up * 0.95f, step.Reach, finalDmg, finalPoise, step.KnockVelocity, step.BreaksShield, step.CausesWallBowling);
                    break;

                case AttackMotionStyle.HookPull:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 2.1f, 1.0f, 0f), -dir, slashColor, 1.85f, 0f, isHeavy: true);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.55f), 0.95f, 0f), step.Reach * 0.62f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false);
                    break;

                case AttackMotionStyle.OverheadSmash:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 1.1f, 1.15f, 0f), dir, slashColor, 1.90f, -32f, isHeavy: true);
                    GameFeelDirector.Instance?.SpawnGroundCrater(heroPos + new Vector3(dir * 1.25f, 0.04f, 0f), 1.05f);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(heroPos + new Vector3(dir * 1.25f, 0.12f, 0f), slashColor, step.Reach * 1.15f, 0.24f, flatGround: true);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.55f), 0.85f, 0f), step.Reach * 0.78f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, step.CausesWallBowling);
                    break;

                case AttackMotionStyle.UppercutLaunch:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 0.95f, 1.25f, 0f), dir, slashColor, 1.65f, 45f, isHeavy: step.BreaksShield);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.55f), 1.05f, 0f), step.Reach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false);
                    break;

                default:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * (step.Reach * 0.58f), 0.95f, 0f), dir, slashColor, 1.45f, 0f, isHeavy: step.BreaksShield || step.CausesWallBowling);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.58f), 0.95f, 0f), step.Reach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, step.CausesWallBowling);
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

        private void DealMeleeArea(Vector3 center, float radius, float dmg, float poise, Vector2 knockVel, bool breaksShield, bool causesBowling)
        {
            int dir = knockVel.x >= 0f ? 1 : -1;
            BreakableProp2D.HitPropsNear(center, radius + 0.3f);
            StreetHazard2D.TriggerHazardsNear(center, radius + 0.35f, dir);

            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector3 ec = enemy.transform.position + Vector3.up * 0.95f;
                if (Vector2.Distance(center, ec) <= radius)
                {
                    enemy.ApplyLaunchAndHit(dmg, poise, knockVel, breaksShield, startBowling: causesBowling);
                    hits++;
                }
            }
            RegisterLandedHits(hits, breaksShield || causesBowling);
        }

        private void DealRadial360Area(Vector3 center, float radius, float dmg, float poise, Vector2 knockSpeed, bool breaksShield, bool causesBowling)
        {
            BreakableProp2D.HitPropsNear(center, radius + 0.3f);
            StreetHazard2D.TriggerHazardsNear(center, radius + 0.35f, ActiveHero != null ? ActiveHero.Facing : 1);

            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector3 ec = enemy.transform.position + Vector3.up * 0.95f;
                if (Vector2.Distance(center, ec) <= radius)
                {
                    int outDir = enemy.transform.position.x >= center.x ? 1 : -1;
                    enemy.ApplyLaunchAndHit(dmg, poise, new Vector2(outDir * Mathf.Abs(knockSpeed.x), knockSpeed.y),
                        breaksShield, startBowling: causesBowling);
                    hits++;
                }
            }
            RegisterLandedHits(hits, breaksShield || causesBowling);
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
            if (heavyFeel)
            {
                _consecutiveNormalStyleHits = 0;
                AddStylePoints(hits * 9f);
            }
            else
            {
                _consecutiveNormalStyleHits += hits;
                float perHit = _consecutiveNormalStyleHits <= 6 ? 6f : 3f;
                AddStylePoints(hits * perHit);
            }
            _comboCounterDecay = 3.5f;
            if (NailAmmo < CombatTuning.NailPistolMaxAmmo)
                NailAmmo = Mathf.Min(CombatTuning.NailPistolMaxAmmo, NailAmmo + 1);

            // Cap multi-hit energy scaling so hitting a crowd doesn't grant instant full Ult!
            int capped = Mathf.Min(hits, 2);
            float traitGain = capped * (heavyFeel ? 9f : 6f);
            if (ActiveHeroId == HeroId.Luo)
                GrantCombatEnergy(luoRage: traitGain, xiaForge: 0f, ultimate: capped * 5f);
            else
                GrantCombatEnergy(luoRage: 0f, xiaForge: traitGain, ultimate: capped * 5f);

            AudioDirector.Instance?.Play(heavyFeel ? SfxId.HitFleshHeavy : SfxId.HitFleshLight);
            float hitstop = _pendingIsFinisher ? 0.095f : (heavyFeel ? CombatTuning.HitstopHeavy : CombatTuning.HitstopLight);
            GameFeelDirector.Instance?.TriggerHitstop(hitstop);
            GameFeelDirector.Instance?.TriggerShake((_pendingIsFinisher || heavyFeel) ? 0.20f : 0.08f, 0.14f);
        }

        private void AddStylePoints(float pts)
        {
            StyleScore = Mathf.Min(320f, StyleScore + pts);
            _comboCounterDecay = 3.8f;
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
            if (ActiveHero == null || _invulnTimer > 0f) return;

            _invulnTimer = 0.55f;
            bool luoSuperArmor = ActiveHeroId == HeroId.Luo && IsLuoRedHot;
            if (luoSuperArmor)
                amount *= 0.65f; // Red-hot shirtless Luo shrugs off pain with super-armor!
            else
                StyleScore = Mathf.Max(0f, StyleScore - 35f);

            if (ActiveHeroId == HeroId.Luo)
            {
                LuoHp = Mathf.Max(0f, LuoHp - amount);
                GrantCombatEnergy(luoRage: 20f, xiaForge: 0f, ultimate: 6f);
            }
            else
            {
                XiaHp = Mathf.Max(0f, XiaHp - amount);
                GrantCombatEnergy(luoRage: 0f, xiaForge: 10f, ultimate: 6f);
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
                if (otherHp > 0f)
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
