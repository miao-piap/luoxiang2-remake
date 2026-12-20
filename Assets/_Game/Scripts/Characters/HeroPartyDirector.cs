using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Upgraded ZZZ-Style Dual-Protagonist Combat & Synergy Director:
    /// 1. Distinct Luo vs Xia Movesets per Weapon (Luo heavy quakes/launchers/hook-gather/shotgun nails vs
    ///    Xia 360 whirlwinds/momentum hammer slide/backflip piercing nails).
    /// 2. Hold [J] Signature Skills for every weapon & hero!
    /// 3. ZZZ Dual-Relay Swap Assist: Swapping mid-attack leaves the outgoing hero on-field for 0.55s
    ///    finishing a follow-up strike alongside the incoming hero!
    /// 4. Cross-Weapon Nail Detonation + Bowling Launches + Street Hazard interactions + Style Rank (D -> SSS)!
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

        public float LuoHp { get; private set; } = 150f;
        public float LuoMaxHp => 150f;
        public float XiaHp { get; private set; } = 120f;
        public float XiaMaxHp => 120f;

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
        public float StyleScore { get; private set; }
        public string StyleRank =>
            StyleScore >= 160f ? "SSS" :
            StyleScore >= 115f ? "SS" :
            StyleScore >= 80f  ? "S" :
            StyleScore >= 50f  ? "A" :
            StyleScore >= 25f  ? "B" :
            StyleScore >= 10f  ? "C" : "";

        public int TotalParries { get; private set; }
        public int TotalChains { get; private set; }
        public int TotalDualRelays { get; private set; }
        public int TotalSignatureMoves { get; private set; }
        public int TotalProjectilesCleared { get; private set; }

        public bool IsMidAttack => _midAttackWindowTimer > 0f;

        public event Action<string, Color> OnCombatCallout;
        public event Action<WeaponId> OnWeaponUnlocked;
        public event Action OnBothHeroesDown;

        private int _comboStep;
        private float _comboResetTimer;
        private float _attackCooldown;
        private float _midAttackWindowTimer;
        private float _invulnTimer;
        private float _comboCounterDecay;
        private float _nailReloadTimer;
        private Coroutine _relayGhostRoutine;

        private void Awake()
        {
            Instance = this;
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
            SwapCooldownRemaining = 0f;
            ChainWindowRemaining = 0f;
            ChainTarget = null;
            ComboHits = 0;
            StyleScore = 0f;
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

        public string GetCurrentMovesetBanner()
        {
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, CurrentWeapon);
            return Loc.IsZh ? ms.StyleSummaryZh : ms.StyleSummaryEn;
        }

        private void Update()
        {
            var input = InputIntentSource.Instance;
            float dt = Time.deltaTime;

            if (SwapCooldownRemaining > 0f) SwapCooldownRemaining = Mathf.Max(0f, SwapCooldownRemaining - dt);
            if (ChainWindowRemaining > 0f) ChainWindowRemaining = Mathf.Max(0f, ChainWindowRemaining - dt);
            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_midAttackWindowTimer > 0f) _midAttackWindowTimer -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;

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

            if (input.CycleWeaponPressed)
                CycleUnlockedWeapon();

            if (input.SwapPressed)
                TryExecuteSwap();

            if (!ActiveHero.IsSlamDiving)
            {
                // Hold [J] Signature Weapon Skill overrides normal combo recovery!
                if (input.ChargeSpecialPressed)
                {
                    PerformHoldSignatureSkill();
                }
                else if (input.AttackPressed && _attackCooldown <= 0f)
                {
                    PerformNormalComboStep();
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

            // Luo holds heavy weapons upright-ready (+48 deg); Xia holds heavy hammer in low drag-ready stance (-22 deg)!
            float luoScale = CurrentWeapon == WeaponId.Hammer ? 0.82f : (CurrentWeapon == WeaponId.NailPistol ? 0.68f : 0.76f);
            float xiaScale = CurrentWeapon == WeaponId.Hammer ? 0.74f : (CurrentWeapon == WeaponId.NailPistol ? 0.62f : 0.70f);
            float luoRestDeg = CurrentWeapon == WeaponId.NailPistol ? 4f : 48f;
            float xiaRestDeg = CurrentWeapon == WeaponId.NailPistol ? 4f : (CurrentWeapon == WeaponId.Hammer ? -22f : 28f);

            luoHero?.anim?.SetWeaponSprite(spr, luoScale, luoRestDeg);
            xiaHero?.anim?.SetWeaponSprite(spr, xiaScale, xiaRestDeg);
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

        /// <summary>
        /// ZZZ-style Dual Relay Ghost: when swapping mid-attack, the outgoing hero stays visible for 0.52s
        /// delivering a parting heavy strike alongside the incoming partner before vanishing!
        /// </summary>
        private IEnumerator RunOutgoingRelayAssistRoutine(HeroController2D outgoing, HeroId outgoingId, int dir)
        {
            if (outgoing == null) yield break;
            outgoing.gameObject.SetActive(true);
            if (outgoing.anim != null && outgoing.anim.bodyRenderer != null)
            {
                outgoing.anim.bodyRenderer.sortingOrder = SortingOrder.AssistGhostHero;
                outgoing.anim.bodyRenderer.color = new Color(0.85f, 0.94f, 1f, 0.88f);
            }

            var ms = CombatCatalog.GetMoveset(outgoingId, CurrentWeapon);
            outgoing.anim?.PlayAttackPose(0.45f, useSecondaryPose: true, 85f, -55f);
            outgoing.ApplyImpulse(new Vector2(dir * 3.5f, 0f));

            yield return new WaitForSeconds(0.14f);
            if (outgoing != null && ActiveHero != outgoing)
            {
                ExecuteMoveHitbox(outgoing, outgoingId, ms.HoldSignatureMove, ms.SlashColor, isBonusRelay: true);
            }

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
                if (outgoing != null && ActiveHero != outgoing)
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

            Vector3 pos = outgoingHero.transform.position;
            int facing = outgoingHero.Facing;
            bool wasMidAttack = IsMidAttack;

            // 1. Gold Parry Assist!
            EnemyActor2D goldAttacker = FindNearestEnemyInWindow(pos, 4.0f, goldParry: true);
            if (goldAttacker != null && AssistPoints > 0)
            {
                AssistPoints--;
                TotalParries++;
                AddStylePoints(35f);
                SwapCooldownRemaining = CombatTuning.SwapCooldown * 0.45f;
                int dir = goldAttacker.transform.position.x >= pos.x ? 1 : -1;
                Vector3 clashPos = goldAttacker.transform.position + new Vector3(-dir * 1.15f, 0f, 0f);
                clashPos.y = pos.y;

                ActivateSingleHero(standbyId, clashPos, dir, cancelRelayGhost: !wasMidAttack);
                if (wasMidAttack) StartDualRelayGhost(outgoingHero, outgoingId, dir);
                GrantInvulnerability(0.50f);
                goldAttacker.OnParriedByHero(dir);

                AudioDirector.Instance?.Play(SfxId.ParryClang, 0.03f);
                GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
                GameFeelDirector.Instance?.TriggerShake(0.30f, 0.24f);
                GameFeelDirector.Instance?.SpawnShockwaveRing(clashPos + Vector3.up * 1.0f, new Color(1f, 0.86f, 0.20f, 1f), 3.1f, 0.28f);
                ExecuteSwapEntryMove(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_parry"), new Color(1f, 0.88f, 0.24f));
                return SwapActionKind.GoldParryAssist;
            }

            // 2. Red Unblockable Dodge-Swap Bullet-Time Assist!
            EnemyActor2D redAttacker = FindNearestEnemyInWindow(pos, 4.2f, goldParry: false);
            if (redAttacker != null)
            {
                AddStylePoints(30f);
                SwapCooldownRemaining = CombatTuning.SwapCooldown * 0.55f;
                int dir = redAttacker.transform.position.x >= pos.x ? 1 : -1;
                ActivateSingleHero(standbyId, pos + Vector3.right * (-dir * 0.65f), dir, cancelRelayGhost: !wasMidAttack);
                if (wasMidAttack) StartDualRelayGhost(outgoingHero, outgoingId, dir);
                GrantInvulnerability(CombatTuning.RedDodgeInvuln);
                GameFeelDirector.Instance?.TriggerBulletTime(CombatTuning.RedBulletTimeDuration);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                ExecuteSwapEntryMove(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_dodge"), new Color(1f, 0.36f, 0.36f));
                return SwapActionKind.RedDodgeAssist;
            }

            // 3. Dazed Enemy Chain Finisher!
            if (IsChainReady)
            {
                var target = ChainTarget;
                ChainWindowRemaining = 0f;
                ChainTarget = null;
                TotalChains++;
                AddStylePoints(40f);
                AssistPoints = Mathf.Min(CombatTuning.MaxAssistPoints, AssistPoints + 1);
                SwapCooldownRemaining = 0.60f;

                int dir = target.transform.position.x >= pos.x ? 1 : -1;
                Vector3 strikePos = target.transform.position + new Vector3(-dir * 1.25f, 0f, 0f);
                strikePos.y = pos.y;

                ActivateSingleHero(standbyId, strikePos, dir, cancelRelayGhost: false);
                StartDualRelayGhost(outgoingHero, outgoingId, dir);
                GrantInvulnerability(0.50f);
                ExecuteSwapEntryMove(standbyId, isChain: true);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
                GameFeelDirector.Instance?.TriggerShake(0.26f, 0.22f);
                NotifyCallout(Loc.Get("call_chain"), new Color(1f, 0.78f, 0.22f));
                return SwapActionKind.ChainFinisher;
            }

            // 4. Mid-Attack Dual-Relay Cancel OR Normal Tag-In Swap!
            if (SwapCooldownRemaining > 0f) return SwapActionKind.None;

            SwapCooldownRemaining = CombatTuning.SwapCooldown;
            if (wasMidAttack)
            {
                AddStylePoints(22f);
                ActivateSingleHero(standbyId, pos + Vector3.right * (facing * 0.55f), facing, cancelRelayGhost: false);
                StartDualRelayGhost(outgoingHero, outgoingId, facing);
                GrantInvulnerability(0.35f);
                AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
                ExecuteSwapEntryMove(standbyId, isChain: false);
                NotifyCallout(Loc.Get("call_relay"), new Color(0.45f, 0.94f, 1f));
                return SwapActionKind.AssistRelayTag;
            }

            ActivateSingleHero(standbyId, pos, facing, cancelRelayGhost: true);
            GrantInvulnerability(CombatTuning.TagInInvuln);
            AudioDirector.Instance?.Play(SfxId.SwapWhoosh);
            ExecuteSwapEntryMove(standbyId, isChain: false);
            return SwapActionKind.NormalTag;
        }

        private void ExecuteSwapEntryMove(HeroId heroId, bool isChain)
        {
            if (ActiveHero == null) return;
            var ms = CombatCatalog.GetMoveset(heroId, CurrentWeapon);
            var step = isChain ? ms.ChainFinisherMove : ms.TagInMove;

            if (heroId == HeroId.Xia)
            {
                int cleared = CombatTokenPool.ClearEnemyProjectilesNear(ActiveHero.transform.position + Vector3.up * 0.9f, 3.8f);
                TotalProjectilesCleared += cleared;
            }

            ExecuteMoveHitbox(ActiveHero, heroId, step, ms.SlashColor, isBonusRelay: false);
        }

        private void PerformNormalComboStep()
        {
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, CurrentWeapon);
            int len = ms.NormalCombo.Length;
            var step = ms.NormalCombo[_comboStep % len];

            _attackCooldown = step.Cooldown;
            _midAttackWindowTimer = step.Cooldown + 0.22f;
            _comboResetTimer = 1.0f;
            _comboStep = (_comboStep + 1) % len;

            if (ActiveHeroId == HeroId.Xia && !ActiveHero.IsGrounded)
                ActiveHero.TriggerAirHang(0.28f);

            ExecuteMoveHitbox(ActiveHero, ActiveHeroId, step, ms.SlashColor, isBonusRelay: false);
        }

        public void PerformHoldSignatureSkill()
        {
            var ms = CombatCatalog.GetMoveset(ActiveHeroId, CurrentWeapon);
            var step = ms.HoldSignatureMove;
            TotalSignatureMoves++;
            AddStylePoints(18f);

            _attackCooldown = step.Cooldown;
            _midAttackWindowTimer = step.Cooldown + 0.28f;
            _comboStep = 0;

            GameFeelDirector.Instance?.SpawnShockwaveRing(ActiveHero.transform.position + Vector3.up * 0.9f, ms.SlashColor, 1.8f, 0.18f);
            ExecuteMoveHitbox(ActiveHero, ActiveHeroId, step, ms.SlashColor, isBonusRelay: false);
        }

        private void ExecuteMoveHitbox(HeroController2D actor, HeroId heroId, MoveStepSpec step, Color slashColor, bool isBonusRelay)
        {
            if (actor == null) return;
            int dir = actor.Facing;
            bool secondaryPose = step.Style == AttackMotionStyle.OverheadSmash
                                 || step.Style == AttackMotionStyle.SlideCharge
                                 || step.Style == AttackMotionStyle.Whirlwind360;

            actor.anim?.PlayAttackPose(Mathf.Max(0.20f, step.Cooldown * 0.9f), secondaryPose, step.SwingStartDeg, step.SwingEndDeg);

            if (Mathf.Abs(step.LungeSpeed) > 0.2f && !isBonusRelay)
            {
                float vy = step.Style == AttackMotionStyle.BackflipSnipe && step.LungeSpeed < -5f ? 4.2f : (actor.IsGrounded ? 0f : 0.6f);
                actor.ApplyCombatLunge(new Vector2(dir * step.LungeSpeed, vy), 0.18f);
            }

            // 1. Ranged Nail-Gun Archetypes (Luo Shotgun Buckshot Fan vs Xia Piercing Long-Range Snipe!)
            if (step.Style == AttackMotionStyle.ShotgunNailFan || step.Style == AttackMotionStyle.BackflipSnipe)
            {
                if (NailAmmo > 0)
                {
                    NailAmmo--;
                    AudioDirector.Instance?.Play(SfxId.NailFire);
                    if (step.Style == AttackMotionStyle.ShotgunNailFan)
                    {
                        // Luo fires a spread of 3 (or 5 on signature) heavy buckshot nails + close-range blast wave!
                        int pellets = step.Damage >= 26f ? 5 : 3;
                        for (int i = 0; i < pellets; i++)
                        {
                            float ang = (i - (pellets - 1) * 0.5f) * 8.5f;
                            SpawnNailProjectile(actor, dir, ang, 17f, step.Damage * 0.55f, step.PoiseDamage * 0.45f, pins: true, pierce: 1);
                        }
                        GameFeelDirector.Instance?.SpawnShockwaveRing(actor.transform.position + new Vector3(dir * 1.1f, 1.0f, 0f), slashColor, 1.9f, 0.16f);
                        // Point-blank muzzle blast knocks back close foes!
                        DealMeleeArea(actor.transform.position + new Vector3(dir * 1.2f, 1.0f, 0f), 1.45f, step.Damage * 0.5f, step.PoiseDamage,
                            new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false);
                    }
                    else
                    {
                        // Xia fires ultra-fast long-range PIERCING nails (triple burst on signature backflip!)
                        int burst = step.Damage >= 24f ? 3 : 1;
                        for (int b = 0; b < burst; b++)
                        {
                            SpawnNailProjectile(actor, dir, (b - (burst - 1) * 0.5f) * 3.5f, 24f, step.Damage * (burst > 1 ? 0.65f : 1f),
                                step.PoiseDamage * 0.55f, pins: true, pierce: 2);
                        }
                    }
                    return;
                }
            }

            // 2. Distinct Melee Styles
            AudioDirector.Instance?.Play(heroId == HeroId.Luo || step.BreaksShield ? SfxId.SwingHeavy : SfxId.SwingLight);
            Vector3 heroPos = actor.transform.position;

            switch (step.Style)
            {
                case AttackMotionStyle.Whirlwind360:
                    // Hits BOTH sides around Xia with twin cyclone rings!
                    GameFeelDirector.Instance?.SpawnShockwaveRing(heroPos + Vector3.up * 0.9f, slashColor, step.Reach * 1.35f, 0.22f);
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 0.9f, 1.0f, 0f), dir, slashColor, 1.65f);
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(-dir * 0.9f, 1.0f, 0f), -dir, slashColor, 1.65f);
                    DealRadial360Area(heroPos + Vector3.up * 0.95f, step.Reach, step.Damage, step.PoiseDamage, step.KnockVelocity, step.BreaksShield, step.CausesWallBowling);
                    break;

                case AttackMotionStyle.HookPull:
                    // Luo's Pipe Wrench reaches far forward and YANKS enemies right in front of him!
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 2.2f, 1.0f, 0f), -dir, slashColor, 2.0f);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.55f), 0.95f, 0f), step.Reach * 0.62f, step.Damage, step.PoiseDamage,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false);
                    break;

                case AttackMotionStyle.OverheadSmash:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 1.1f, 1.15f, 0f), dir, slashColor, 1.95f, -32f);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(heroPos + new Vector3(dir * 1.25f, 0.15f, 0f), slashColor, step.Reach * 1.2f, 0.26f);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.55f), 0.85f, 0f), step.Reach * 0.78f, step.Damage, step.PoiseDamage,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, step.CausesWallBowling);
                    break;

                case AttackMotionStyle.UppercutLaunch:
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * 0.95f, 1.25f, 0f), dir, slashColor, 1.75f, 45f);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.55f), 1.05f, 0f), step.Reach * 0.75f, step.Damage, step.PoiseDamage,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, false);
                    break;

                default: // HorizontalStrike & SlideCharge
                    GameFeelDirector.Instance?.SpawnSlashArc(heroPos + new Vector3(dir * (step.Reach * 0.58f), 0.95f, 0f), dir, slashColor, 1.50f);
                    DealMeleeArea(heroPos + new Vector3(dir * (step.Reach * 0.58f), 0.95f, 0f), step.Reach * 0.75f, step.Damage, step.PoiseDamage,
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
            GameFeelDirector.Instance?.SpawnShockwaveRing(impactPos + Vector3.up * 0.15f, new Color(1f, 0.74f, 0.20f, 0.96f), 3.4f, 0.28f);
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
            AddStylePoints(hits * (heavyFeel ? 11f : 7f));
            _comboCounterDecay = 3.5f;
            if (NailAmmo < CombatTuning.NailPistolMaxAmmo)
                NailAmmo = Mathf.Min(CombatTuning.NailPistolMaxAmmo, NailAmmo + 1);

            AudioDirector.Instance?.Play(heavyFeel ? SfxId.HitFleshHeavy : SfxId.HitFleshLight);
            GameFeelDirector.Instance?.TriggerHitstop(heavyFeel ? CombatTuning.HitstopHeavy : CombatTuning.HitstopLight);
            GameFeelDirector.Instance?.TriggerShake(heavyFeel ? 0.18f : 0.08f, 0.13f);
        }

        private void AddStylePoints(float pts)
        {
            StyleScore = Mathf.Min(220f, StyleScore + pts);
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
            StyleScore = Mathf.Max(0f, StyleScore - 22f);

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
