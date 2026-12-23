using System;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Upgraded Chapter 1 Enemy & Mini-Boss Actor:
    /// - 4-phase ground-synced stride animation (zero sliding!).
    /// - Air Juggling, Wall-Bounce, and Bowling-Ball chain collisions (knocked enemies bowl through crowds!).
    /// - Nail-Stack Cross-Weapon Synergy: Nails embed into the enemy; hitting a nailed enemy with heavy melee
    ///   or swap strike triggers an explosive NAIL DETONATION that shatters poise & splashes neighbors!
    /// - Wu Shurui Mini-Boss Phase 2 fury + Awakened Citizen flee animation!
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class EnemyActor2D : MonoBehaviour
    {
        public static readonly List<EnemyActor2D> ActiveEnemies = new List<EnemyActor2D>();

        public EnemyId enemyId;
        public CharacterAnimator2D anim;
        public Sprite ringSprite;
        public Sprite circleSprite;
        public Sprite parryGlintSprite;
        public Sprite attackAlertSprite;
        public Sprite stunStarsSprite;
        public Sprite bleedDropSprite;
        public Sprite windDebuffSprite;
        public Sprite nailStuckSprite;
        public Sprite hellfireOrbSprite;
        public Material additiveVfxMaterial;

        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float Poise { get; private set; }
        public float MaxPoise { get; private set; }
        public float Altitude { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsDazed => false; // Legacy poise daze removed in V16
        public bool IsStunned => _stunTimer > 0f;
        public bool IsStunImmune => _isEliteRuntime || _isStunImmuneRuntime
                                    || ((_spec ?? CombatCatalog.GetEnemy(enemyId)) is EnemySpec sp && (sp.IsMiniBoss || sp.IsElite || sp.IsStunImmune));
        public int StunHitStacks => _stunHitStacks;
        public float StunRemaining => _stunTimer;
        public bool HasWindAmpDebuff => _windAmpTimer > 0f;
        public float WindAmpRemaining => _windAmpTimer;
        public const float WindAmpMultiplier = 1.25f;
        public bool IsBleeding => _bleedTimer > 0f;
        public float BleedRemaining => _bleedTimer;
        public bool IsPinned => _pinTimer > 0f;
        public bool IsAirborne => Altitude > 0.14f;
        public bool IsMiniBoss => _spec != null && _spec.IsMiniBoss;
        public float ShieldHp { get; private set; }
        public float MaxShieldHp { get; private set; }
        public bool ShieldIntact => ShieldHp > 0f;
        public bool IsTutorialShieldGuard { get; private set; }
        public bool ChainConsumed { get; private set; }
        public bool IsPacifiedNpc { get; private set; }
        public bool IsCutscenePuppet { get; private set; }
        public int EmbeddedNails { get; private set; }
        public TelegraphType ActiveTelegraph { get; private set; } = TelegraphType.None;

        public void MarkChainConsumed() => ChainConsumed = true;

        public bool InGoldParryWindow =>
            ActiveTelegraph == TelegraphType.GoldParry && _windupRemaining > 0f &&
            _windupRemaining <= CombatTuning.GoldParryWindow;

        public bool InRedDodgeWindow =>
            ActiveTelegraph == TelegraphType.RedUnblockable && _windupRemaining > 0f &&
            _windupRemaining <= 0.45f;

        public event Action<EnemyActor2D> OnEnteredDaze;
        public event Action<EnemyActor2D> OnDefeated;

        public static int TotalBowlingCrashes { get; private set; }
        public static int TotalNailDetonations { get; private set; }
        public static int TotalWallBounces { get; private set; }

        private EnemySpec _spec;
        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private float _dazeTimer;
        private float _pinTimer;
        private float _hurtStaggerTimer;
        private float _bowlingTimer;
        private bool _wallBouncedThisFlight;
        private float _attackCooldown;
        private float _windupRemaining;
        private float _windupTotal = 0.62f;
        private float _auraBuffTimer;
        private float _hasteBuffTimer;
        private float _shieldChargeTimer;
        private int _shieldChargeDir = 1;
        private float _bossRuneTimer = 4.5f;
        private float _verticalVel;
        private float _knockVelX;
        private float _groundY;
        private float _laneFlankOffset;
        private bool _bossEnraged;
        private bool _bossSummonedGuards;
        private int _bossComboFlurryRemaining;
        private int _consecutiveStaggers;
        private int _airJuggleHits;
        private float _staggerResetTimer;
        private float _counterArmorTimer;
        private float _overrideMaxHp = -1f;
        private bool _isEliteRuntime;
        private bool _isStunImmuneRuntime;
        private float _stunTimer;
        private int _stunHitStacks;
        private float _stunStackDecayTimer;
        private float _windAmpTimer;
        private float _bleedTimer;
        private float _bleedTickTimer;
        private float _bleedTickDamage = 12f;
        private bool _awakenedFleeing;
        private bool _alertSfxPlayed; // Ailisi: enemy-alert sting once per enemy, on first windup
        private float _fleeTimer;
        private int _fleeDir = 1;

        private Transform _hudRoot;
        private Transform _hpFill;
        private Transform _shieldBg;
        private Transform _shieldFill;
        private Transform _poiseFill;
        private SpriteRenderer _telegraphRing;
        private SpriteRenderer _alertBadge;
        private SpriteRenderer _stunStarsBadge;
        private SpriteRenderer _windDebuffBadge;
        private SpriteRenderer _bleedBadge;
        private SpriteRenderer _chargeLaneIndicator;
        private SpriteRenderer _dazeRing;
        private SpriteRenderer _bellBadgeRenderer;
        private readonly List<GameObject> _stuckNailVisuals = new List<GameObject>();
        private readonly HashSet<EnemyActor2D> _bowledVictimsThisFlight = new HashSet<EnemyActor2D>();

        private void Awake()
        {
            _spec = CombatCatalog.GetEnemy(enemyId);
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.freezeRotation = true;
            _rb.gravityScale = 0f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (_col != null) _col.isTrigger = true;
            _groundY = Mathf.Clamp(transform.position.y, StreetBounds.LaneMinY, StreetBounds.LaneMaxY);
            transform.position = new Vector3(transform.position.x, _groundY, 0f);
            _laneFlankOffset = UnityEngine.Random.Range(-0.42f, 0.42f);
        }

        private void OnEnable()
        {
            if (!ActiveEnemies.Contains(this))
                ActiveEnemies.Add(this);
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
            CombatTokenPool.Release(this);
        }

        private void Start()
        {
            if (IsCutscenePuppet)
            {
                if (anim != null) anim.SetGroundReferenceY(_groundY);
                return;
            }
            _spec = CombatCatalog.GetEnemy(enemyId);
            MaxHp = Hp = _overrideMaxHp > 0f ? _overrideMaxHp : _spec.MaxHp;
            MaxPoise = _spec.MaxPoise;
            Poise = 0f;
            if (!IsTutorialShieldGuard)
            {
                MaxShieldHp = _spec.HasFrontShield ? 100f : 0f;
                ShieldHp = MaxShieldHp;
            }
            _attackCooldown = UnityEngine.Random.Range(0.25f, 0.65f);
            if (anim != null) anim.SetGroundReferenceY(_groundY);
            BuildOverheadBars();
            UpdateOverheadBars();
        }

        public void ConfigureAsTutorialShieldGuard(float maxShieldHp = 100f)
        {
            IsTutorialShieldGuard = true;
            MaxShieldHp = maxShieldHp;
            ShieldHp = maxShieldHp;
            _attackCooldown = 0.55f;
            UpdateOverheadBars();
        }

        // v43 capture dummy: no attacks/charge, but still a real
        // hittable enemy (arc clip + contact burst + recoil apply).
        // Pacified NPCs skip arc clip, so they cannot be used.
        private bool _captureDummy;
        public void SetCaptureDummy()
        {
            _captureDummy = true;
            _attackCooldown = 999f;
            _shieldChargeTimer = 0f;
            CancelWindup();
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        public void ConfigureAsElite(bool elite = true) => _isEliteRuntime = elite;
        public void SetStunImmune(bool immune) => _isStunImmuneRuntime = immune;

        public void SetCutscenePuppet(bool puppet)
        {
            IsCutscenePuppet = puppet;
            if (puppet)
            {
                ActiveEnemies.Remove(this);
                CombatTokenPool.Release(this);
                if (_col != null) _col.enabled = false;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                if (_hudRoot != null) _hudRoot.gameObject.SetActive(false);
                if (_alertBadge != null) _alertBadge.enabled = false;
                if (_stunStarsBadge != null) _stunStarsBadge.enabled = false;
                if (_windDebuffBadge != null) _windDebuffBadge.enabled = false;
                if (_bleedBadge != null) _bleedBadge.enabled = false;
                if (_chargeLaneIndicator != null) _chargeLaneIndicator.enabled = false;
            }
            else if (_col != null)
            {
                _col.enabled = true;
            }
        }

        public void SetPacifiedNpc(bool pacified, float customMaxHp = -1f)
        {
            IsPacifiedNpc = pacified;
            if (customMaxHp > 0f)
            {
                _overrideMaxHp = customMaxHp;
                MaxHp = Hp = customMaxHp;
                UpdateOverheadBars();
            }
            if (pacified)
            {
                CancelWindup();
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                anim?.SetFacing(-1);
            }
            else
            {
                _attackCooldown = 1.25f;
            }
        }

        private void BuildOverheadBars()
        {
            if (circleSprite == null) return;

            // Boss already has the top-center cinematic Boss Bar -> NO overhead clutter!
            if (!IsMiniBoss)
            {
                _hudRoot = new GameObject("OverheadStatus").transform;
                _hudRoot.SetParent(transform, false);
                _hudRoot.localPosition = new Vector3(0f, 2.38f, 0f);

                float w = 0.80f;
                MakeBarPart("HpBg", Vector3.zero, new Vector2(w + 0.04f, 0.08f), new Color(0.06f, 0.05f, 0.08f, 0.78f), SortingOrder.TelegraphBadges);
                _hpFill = MakeBarPart("HpFill", Vector3.zero, new Vector2(w, 0.055f),
                    new Color(0.90f, 0.22f, 0.22f, 0.94f), SortingOrder.TelegraphBadges + 1);
                _shieldBg = MakeBarPart("ShieldBg", new Vector3(0f, -0.075f, 0f), new Vector2(w + 0.04f, 0.065f),
                    new Color(0.05f, 0.06f, 0.12f, 0.82f), SortingOrder.TelegraphBadges);
                _shieldFill = MakeBarPart("ShieldFill", new Vector3(0f, -0.075f, 0f), new Vector2(w, 0.044f),
                    new Color(0.24f, 0.82f, 1.0f, 0.96f), SortingOrder.TelegraphBadges + 1);
                bool showShield = MaxShieldHp > 0f && ShieldHp > 0f;
                _shieldBg.gameObject.SetActive(showShield);
                _shieldFill.gameObject.SetActive(showShield);
                _hudRoot.gameObject.SetActive(showShield); // Show immediately for Riot Shield Guards!
            }

            // V19 Clean Comic "!" Alert Badge above head (ZERO giant spinning star blocking enemy body!)
            if (attackAlertSprite != null)
            {
                var abGo = new GameObject("AttackAlertBadge");
                abGo.transform.SetParent(transform, false);
                abGo.transform.localPosition = new Vector3(0f, IsMiniBoss ? 2.75f : 2.66f, 0f);
                _alertBadge = abGo.AddComponent<SpriteRenderer>();
                _alertBadge.sprite = attackAlertSprite;
                _alertBadge.sortingOrder = SortingOrder.TelegraphBadges + 3;
                _alertBadge.enabled = false;
            }

            // Flat asphalt lane indicator strictly for straight-line Riot Guard Shield Charge
            if (enemyId == EnemyId.Guard)
            {
                var laneGo = new GameObject("ChargeLaneIndicator");
                laneGo.transform.SetParent(transform, false);
                laneGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                _chargeLaneIndicator = laneGo.AddComponent<SpriteRenderer>();
                _chargeLaneIndicator.sprite = Texture2DSpriteCache.WhiteSquare;
                _chargeLaneIndicator.sortingOrder = SortingOrder.GroundDecals + 3;
                _chargeLaneIndicator.enabled = false;
            }
            // V26 Compact hand-inked dizzy stars badge shown strictly during 3-hit hammer stun!
            if (stunStarsSprite != null)
            {
                var stGo = new GameObject("StunStarsBadge");
                stGo.transform.SetParent(transform, false);
                stGo.transform.localPosition = new Vector3(0f, IsMiniBoss ? 2.86f : 2.66f, 0f);
                stGo.transform.localScale = Vector3.one * 0.42f;
                _stunStarsBadge = stGo.AddComponent<SpriteRenderer>();
                _stunStarsBadge.sprite = stunStarsSprite;
                _stunStarsBadge.sortingOrder = SortingOrder.TelegraphBadges + 4;
                _stunStarsBadge.enabled = false;
            }

            if (windDebuffSprite != null)
            {
                var wbGo = new GameObject("WindDebuffBadge");
                wbGo.transform.SetParent(transform, false);
                wbGo.transform.localPosition = new Vector3(-0.60f, IsMiniBoss ? 2.52f : 2.38f, 0f);
                wbGo.transform.localScale = Vector3.one * 0.26f;
                _windDebuffBadge = wbGo.AddComponent<SpriteRenderer>();
                _windDebuffBadge.sprite = windDebuffSprite;
                _windDebuffBadge.sortingOrder = SortingOrder.TelegraphBadges + 4;
                _windDebuffBadge.enabled = false;
            }
            if (bleedDropSprite != null)
            {
                var bdGo = new GameObject("BleedBadge");
                bdGo.transform.SetParent(transform, false);
                bdGo.transform.localPosition = new Vector3(0.60f, IsMiniBoss ? 2.52f : 2.38f, 0f);
                bdGo.transform.localScale = Vector3.one * 0.25f;
                _bleedBadge = bdGo.AddComponent<SpriteRenderer>();
                _bleedBadge.sprite = bleedDropSprite;
                _bleedBadge.sortingOrder = SortingOrder.TelegraphBadges + 4;
                _bleedBadge.enabled = false;
            }

            // DazeHalo removed in V16 (legacy poise daze cancelled!)
        }

        private Transform MakeBarPart(string partName, Vector3 localPos, Vector2 size, Color col, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(_hudRoot, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Texture2DSpriteCache.WhiteSquare;
            sr.color = col;
            sr.sortingOrder = order;
            return go.transform;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Awakened citizen fleeing off-stage after bronze bell trance shatters!
            if (_awakenedFleeing)
            {
                _fleeTimer -= dt;
                anim?.SetFacing(_fleeDir);
                _rb.linearVelocity = new Vector2(_fleeDir * 6.8f, _rb.linearVelocity.y);
                anim?.TickLocomotion(_rb.linearVelocity.x, 4.5f, !IsAirborne, dt);
                if (anim != null && anim.bodyRenderer != null)
                {
                    Color c = anim.bodyRenderer.color;
                    c.a = Mathf.Clamp01(_fleeTimer / 0.65f);
                    anim.bodyRenderer.color = c;
                }
                if (_fleeTimer <= 0f)
                    Destroy(gameObject);
                return;
            }

            if (IsDead || IsCutscenePuppet) return;

            // V28 Tick Wind Vulnerability (+25% team-wide dmg) & Non-Stacking Bleed DoT
            if (_windAmpTimer > 0f)
            {
                _windAmpTimer = Mathf.Max(0f, _windAmpTimer - dt);
                if (_windDebuffBadge != null) _windDebuffBadge.enabled = _windAmpTimer > 0f;
            }
            if (_bleedTimer > 0f)
            {
                _bleedTimer = Mathf.Max(0f, _bleedTimer - dt);
                _bleedTickTimer -= dt;
                if (_bleedBadge != null) _bleedBadge.enabled = _bleedTimer > 0f;
                if (_bleedTickTimer <= 0f)
                {
                    _bleedTickTimer = 1.0f;
                    float tickDmg = _bleedTickDamage * (HasWindAmpDebuff ? WindAmpMultiplier : 1f);
                    int roundedTick = Mathf.Max(1, Mathf.RoundToInt(tickDmg));
                    TakeRawDamageOnly(roundedTick, 0f);
                    GameplayUiEvents.EmitFloatingText(transform.position + new Vector3(0.95f, 2.05f, 0f),
                        $"-{roundedTick}", new Color(0.96f, 0.24f, 0.30f), 19, 0.45f);
                    if (Hp <= 0f)
                    {
                        BreakTranceAndDefeat(1);
                        return;
                    }
                    UpdateOverheadBars();
                }
            }

            if (IsPacifiedNpc)
            {
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                anim?.SetFacing(-1);
                anim?.TickLocomotion(0f, _spec != null ? _spec.MoveSpeed : 2f, true, dt);
                return;
            }

            // Integrate 2.5D knockup / air-juggle altitude cleanly on visualRoot (ground Y stays on street lane!)
            if (Altitude > 0f || _verticalVel > 0f)
            {
                _verticalVel -= 32.0f * dt;
                Altitude += _verticalVel * dt;
                if (Altitude <= 0f)
                {
                    Altitude = 0f;
                    _verticalVel = 0f;
                }
            }
            anim?.SetAltitude(Altitude);

            // Keep Y strictly inside the 2.5D walkable street lane!
            float cy = Mathf.Clamp(transform.position.y, StreetBounds.LaneMinY, StreetBounds.LaneMaxY);
            if (!Mathf.Approximately(cy, transform.position.y))
                _rb.position = new Vector2(_rb.position.x, cy);
            _groundY = cy;

            float hasteMul = _hasteBuffTimer > 0f ? 1.35f : 1.0f;
            if (_hasteBuffTimer > 0f) _hasteBuffTimer -= dt;

            _attackCooldown -= dt * hasteMul;
            _auraBuffTimer -= dt;
            if (_bossEnraged) _bossRuneTimer -= dt;
            if (_pinTimer > 0f) _pinTimer -= dt;
            if (_hurtStaggerTimer > 0f) _hurtStaggerTimer -= dt;
            if (_counterArmorTimer > 0f) _counterArmorTimer -= dt;
            if (_staggerResetTimer > 0f)
            {
                _staggerResetTimer -= dt;
                if (_staggerResetTimer <= 0f) _consecutiveStaggers = 0;
            }

            // Guard Straight Shield-Charge (player dodges up/down on Y-axis to flank behind!)
            if (_shieldChargeTimer > 0f)
            {
                _shieldChargeTimer -= dt;
                _rb.linearVelocity = new Vector2(_shieldChargeDir * 11.2f, 0f);
                var h = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
                if (h != null && Mathf.Abs(h.transform.position.x - transform.position.x) <= 0.95f &&
                    Mathf.Abs(h.transform.position.y - transform.position.y) <= 0.58f && h.Altitude <= 0.9f)
                {
                    HeroPartyDirector.Instance?.ApplyHeroDamage(_spec.Damage, _shieldChargeDir, unblockable: true);
                    _shieldChargeTimer = 0f;
                }
                UpdateOverheadBars();
                anim?.TickLocomotion(_rb.linearVelocity.x, _spec.MoveSpeed, !IsAirborne, dt);
                return;
            }

            if (_captureDummy)
            {
                // Acceptance dummy: no AI, no attacks; brace/knock
                // slide still plays so recoil reads in capture.
                _attackCooldown = 999f;
                if (_hurtStaggerTimer > 0f && Mathf.Abs(_knockVelX) > 0.05f)
                {
                    _rb.linearVelocity = new Vector2(_knockVelX, 0f);
                    _knockVelX = Mathf.MoveTowards(_knockVelX, 0f, 18.0f * dt);
                }
                else if (_rb != null)
                    _rb.linearVelocity = Vector2.zero;
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, _spec != null ? _spec.MoveSpeed : 2f, !IsAirborne, dt);
                return;
            }

            // Bowling-ball collision & Camera/Stage Edge Wall-Bounce check while flying!
            if (_bowlingTimer > 0f)
            {
                _bowlingTimer -= dt;
                TickBowlingAndWallBounce();
            }
            else if (!IsAirborne)
            {
                _wallBouncedThisFlight = false;
                _bowledVictimsThisFlight.Clear();
            }
            if (!IsAirborne)
                _airJuggleHits = 0;

            // V26 3-Hit Hammer Stun Decay & Active Stun Lock (non-stacking, immune on Elites/Bosses!)
            if (_stunStackDecayTimer > 0f)
            {
                _stunStackDecayTimer -= dt;
                if (_stunStackDecayTimer <= 0f) _stunHitStacks = 0;
            }
            if (_stunTimer > 0f)
            {
                _stunTimer -= dt;
                if (Mathf.Abs(_knockVelX) > 0.05f)
                {
                    _rb.linearVelocity = new Vector2(_knockVelX, 0f);
                    _knockVelX = Mathf.MoveTowards(_knockVelX, 0f, 18.0f * dt);
                }
                else
                {
                    _rb.linearVelocity = Vector2.zero;
                }
                if (_stunStarsBadge != null)
                {
                    _stunStarsBadge.enabled = true;
                    float baseY = IsMiniBoss ? 2.86f : 2.66f;
                    _stunStarsBadge.transform.localPosition = new Vector3(
                        Mathf.Sin(Time.time * 9.0f) * 0.08f,
                        baseY + Mathf.Cos(Time.time * 6.0f) * 0.04f,
                        0f);
                }
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, _spec != null ? _spec.MoveSpeed : 2f, !IsAirborne, dt);
                if (_stunTimer <= 0f)
                {
                    _stunTimer = 0f;
                    if (_stunStarsBadge != null) _stunStarsBadge.enabled = false;
                }
                return;
            }

            // Daze stun removed in V16!
            _dazeTimer = 0f;

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero == null)
            {
                anim?.TickLocomotion(0f, _spec.MoveSpeed, !IsAirborne, dt);
                return;
            }

            // Airborne juggle physics: keep enemy suspended slightly longer when hit mid-air!
            if (IsAirborne || _hurtStaggerTimer > 0f || IsPinned)
            {
                _knockVelX = Mathf.MoveTowards(_knockVelX, 0f, (IsAirborne ? 4f : 18f) * dt);
                _rb.linearVelocity = new Vector2(_knockVelX, 0f);
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, _spec.MoveSpeed, !IsAirborne, dt);
                return;
            }

            float dx = hero.transform.position.x - transform.position.x;
            float dy = hero.transform.position.y - transform.position.y;
            float dist = Mathf.Abs(dx);
            float distY = Mathf.Abs(dy);
            int dirToHero = dx >= 0f ? 1 : -1;

            // Wu Shurui Boss Phase 2: cast 2 delayed Hellfire Rune Circles directly under hero's XY lane!
            if (IsMiniBoss && _bossEnraged && _bossRuneTimer <= 0f && GameFeelDirector.Instance != null && GameFeelDirector.Instance.bossRuneCircleSprite != null)
            {
                _bossRuneTimer = 4.8f;
                Vector3 hp = hero.transform.position;
                StreetGroundHazard2D.Spawn(
                    GroundZoneKind.BossHellfireCircle, hp,
                    GameFeelDirector.Instance.bossRuneCircleSprite,
                    duration: 1.05f, radiusX: 1.35f, radiusY: 0.65f, damage: 26f,
                    color: new Color(1f, 0.40f, 0.58f, 0.90f),
                    mat: GameFeelDirector.Instance.additiveVfxMaterial,
                    flipbookFrames: GameFeelDirector.Instance.bossRuneCircleSeq);
                StreetGroundHazard2D.Spawn(
                    GroundZoneKind.BossHellfireCircle, hp + new Vector3(dirToHero * 2.2f, UnityEngine.Random.Range(-0.85f, 0.85f), 0f),
                    GameFeelDirector.Instance.bossRuneCircleSprite,
                    duration: 1.15f, radiusX: 1.35f, radiusY: 0.65f, damage: 26f,
                    color: new Color(1f, 0.40f, 0.58f, 0.90f),
                    mat: GameFeelDirector.Instance.additiveVfxMaterial,
                    flipbookFrames: GameFeelDirector.Instance.bossRuneCircleSeq);
            }

            // Active Telegraph Windup
            if (ActiveTelegraph != TelegraphType.None)
            {
                _rb.linearVelocity = Vector2.zero;
                _windupRemaining -= dt;
                UpdateTelegraphVisual();
                if (_windupRemaining <= 0f)
                    ExecuteAttack(hero, dirToHero);
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, _spec.MoveSpeed, true, dt);
                return;
            }

            anim?.SetFacing(dirToHero);

            float speedMul = (_bossEnraged ? 1.25f : 1f) * hasteMul;
            float vx = 0f;
            float vy = 0f;
            if (dist > _spec.PreferredRange + 0.25f && dist < 16f)
                vx = dirToHero * _spec.MoveSpeed * speedMul;
            else if (_spec.ThrowsProjectiles && dist < 3.6f)
                vx = -dirToHero * (_spec.MoveSpeed * 0.85f);

            if (Mathf.Abs(dy) > 0.16f && dist < 14f)
                vy = Mathf.Sign(dy) * _spec.MoveSpeed * 0.62f * speedMul;

            _rb.linearVelocity = new Vector2(vx, vy);

            bool alignedForAttack = _spec.ThrowsProjectiles || distY <= 0.85f;
            if (alignedForAttack && dist <= _spec.AttackRange && _attackCooldown <= 0f && CombatTokenPool.TryAcquire(this))
                BeginWindup(dist);

            UpdateOverheadBars();
            anim?.TickLocomotion(Mathf.Sqrt(vx * vx + vy * vy), _spec.MoveSpeed, true, dt);
        }

        private void TickBowlingAndWallBounce()
        {
            float vx = _rb.linearVelocity.x;
            if (Mathf.Abs(vx) < 3.5f) return;

            // 1. Bowling crash into other standing enemies!
            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var other = ActiveEnemies[i];
                if (other == null || other == this || other.IsDead || _bowledVictimsThisFlight.Contains(other))
                    continue;

                if (Mathf.Abs(other.transform.position.x - transform.position.x) <= 0.95f &&
                    Mathf.Abs(other.transform.position.y - transform.position.y) <= 1.35f)
                {
                    _bowledVictimsThisFlight.Add(other);
                    TotalBowlingCrashes++;
                    int dir = vx >= 0f ? 1 : -1;
                    other.ApplyLaunchAndHit(24f, 34f, new Vector2(dir * 8.5f, 5.8f), breaksShield: true);
                    AudioDirector.Instance?.Play(SfxId.HitFleshHeavy);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(other.transform.position + Vector3.up * 0.9f, new Color(1f, 0.78f, 0.25f, 0.9f), 1.8f, 0.20f);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_bowling"), new Color(1f, 0.80f, 0.24f));
                }
            }

            // 2. Camera / Arena Screen-Edge Wall Bounce back toward the player for extended combos!
            if (!_wallBouncedThisFlight && Camera.main != null)
            {
                float camX = Camera.main.transform.position.x;
                float halfW = Camera.main.orthographicSize * Camera.main.aspect - 0.85f;
                float leftWall = camX - halfW;
                float rightWall = camX + halfW;

                if ((transform.position.x >= rightWall && vx > 4f) || (transform.position.x <= leftWall && vx < -4f))
                {
                    _wallBouncedThisFlight = true;
                    TotalWallBounces++;
                    _rb.linearVelocity = new Vector2(-vx * 0.62f, Mathf.Max(_rb.linearVelocity.y, 6.2f));
                    TakeRawDamageOnly(14f, 18f);
                    AudioDirector.Instance?.Play(SfxId.HitFleshHeavy);
                    GameFeelDirector.Instance?.TriggerShake(0.18f, 0.14f);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(1f, 0.90f, 0.40f, 0.95f), 2.0f, 0.22f);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_wall_bounce"), new Color(1f, 0.88f, 0.32f));
                }
            }
        }

        private int _pendingAttackIdx;
        private int _nextBasicAttackIdx;

        private void BeginWindup(float distToHero)
        {
            if (IsMiniBoss)
            {
                // Wu Shurui (Tiefling Boss): alternates 3-orb Hellfire Fan, Shadow-Step Gold-Parryable Cane Thrust, and Phase 2 Infernal Pillar!
                if (_bossEnraged && _bossComboFlurryRemaining == 0 && UnityEngine.Random.value < 0.55f)
                    _bossComboFlurryRemaining = 1;

                bool doRedInfernal = _bossComboFlurryRemaining == 0 && UnityEngine.Random.value < 0.34f;
                ActiveTelegraph = doRedInfernal ? TelegraphType.RedUnblockable : TelegraphType.GoldParry;
                _windupRemaining = (doRedInfernal ? CombatTuning.RedWindup : CombatTuning.YellowWindup) * (_bossEnraged ? 0.84f : 1f);
                _pendingAttackIdx = doRedInfernal ? 1 : (_nextBasicAttackIdx++ % 2);
            }
            else if (enemyId == EnemyId.Guard && ShieldIntact && UnityEngine.Random.value < 0.45f)
            {
                // Riot Guard alternates Gold baton swing with Red Unblockable straight shield-charge (only while shield intact!)
                ActiveTelegraph = TelegraphType.RedUnblockable;
                _windupRemaining = CombatTuning.RedWindup;
                _pendingAttackIdx = 0; // Shield bash frames = atk1_0..1!
            }
            else
            {
                ActiveTelegraph = _spec.PrimaryTelegraph;
                _windupRemaining = ActiveTelegraph == TelegraphType.RedUnblockable
                    ? CombatTuning.RedWindup
                    : CombatTuning.YellowWindup;
                _pendingAttackIdx = (enemyId == EnemyId.Guard && ShieldIntact) ? 1 : (_nextBasicAttackIdx++ % 2);
            }
            _windupTotal = Mathf.Max(0.1f, _windupRemaining);
            anim?.PlayAttackWindup(_pendingAttackIdx, _windupRemaining,
                ActiveTelegraph == TelegraphType.RedUnblockable ? AttackMotionStyle.SlideCharge : AttackMotionStyle.HorizontalStrike);
            // ONE clean brief highlight pulse at start of windup (NO continuous neon red face tint!)
            anim?.TriggerFlash(new Color(1f, 0.96f, 0.84f, 1f), 0.09f);
            UpdateTelegraphVisual();
            if (!_alertSfxPlayed && !IsMiniBoss)
            {
                _alertSfxPlayed = true;
                AudioDirector.Instance?.Play(SfxId.EnemyAlert, 0f, transform.position.x);
            }
            if (ActiveTelegraph == TelegraphType.GoldParry)
                AudioDirector.Instance?.Play(SfxId.SwingLight, 0.25f, transform.position.x);
            else if (ActiveTelegraph == TelegraphType.RedUnblockable)
                AudioDirector.Instance?.Play(SfxId.SwingHeavy, -0.22f, transform.position.x);
            Chapter1StageDirector.Instance?.NotifyEnemyWindupStarted(this);
        }

        private void UpdateTelegraphVisual()
        {
            if (ActiveTelegraph == TelegraphType.None)
            {
                if (_alertBadge != null) _alertBadge.enabled = false;
                if (_stunStarsBadge != null) _stunStarsBadge.enabled = false;
                if (_windDebuffBadge != null) _windDebuffBadge.enabled = false;
                if (_bleedBadge != null) _bleedBadge.enabled = false;
                if (_chargeLaneIndicator != null) _chargeLaneIndicator.enabled = false;
                return;
            }

            bool isHeavy = ActiveTelegraph == TelegraphType.RedUnblockable;
            float elapsed = Mathf.Max(0f, _windupTotal - _windupRemaining);
            float popT = Mathf.Clamp01(elapsed / 0.11f);
            // Crisp elastic pop-in (0 -> 0.44 -> 0.36) cleanly above head/HP bar with extra breathing room
            float badgeScale = popT < 0.65f
                ? Mathf.Lerp(0.05f, 0.44f, popT / 0.65f)
                : Mathf.Lerp(0.44f, 0.36f, (popT - 0.65f) / 0.35f);
            float floatY = (IsMiniBoss ? 2.86f : 2.74f) + Mathf.Lerp(0f, 0.08f, Ease.OutCubic(popT));

            if (_alertBadge != null)
            {
                _alertBadge.enabled = true;
                _alertBadge.color = isHeavy
                    ? new Color(1f, 0.30f, 0.20f, 1f)
                    : new Color(1f, 0.84f, 0.24f, 1f);
                _alertBadge.transform.localPosition = new Vector3(0f, floatY, 0f);
                _alertBadge.transform.localScale = Vector3.one * badgeScale;
                _alertBadge.transform.localRotation = Quaternion.identity;
            }

            if (_chargeLaneIndicator != null)
            {
                bool showLane = enemyId == EnemyId.Guard && isHeavy && ShieldIntact;
                _chargeLaneIndicator.enabled = showLane;
                if (showLane)
                {
                    int dir = anim != null ? anim.Facing : 1;
                    float len = 4.2f;
                    float pulse = 0.22f + 0.16f * Mathf.Clamp01(elapsed / Mathf.Max(0.1f, _windupTotal));
                    _chargeLaneIndicator.color = new Color(0.95f, 0.22f, 0.18f, pulse);
                    _chargeLaneIndicator.transform.localPosition = new Vector3(dir * len * 0.5f, 0.04f, 0f);
                    _chargeLaneIndicator.transform.localScale = new Vector3(len, 0.34f, 1f);
                }
            }
        }

        private void ExecuteAttack(HeroController2D hero, int dir)
        {
            TelegraphType firedType = ActiveTelegraph;
            CancelWindup();

            if (IsMiniBoss && _bossComboFlurryRemaining > 0)
            {
                _bossComboFlurryRemaining--;
                _attackCooldown = 0.25f; // Immediate 2nd swing in boss flurry!
            }
            else
            {
                _attackCooldown = IsMiniBoss
                    ? UnityEngine.Random.Range(0.50f, 0.85f)
                    : UnityEngine.Random.Range(0.65f, 1.05f);
            }

            anim?.SetFacing(dir);
            anim?.PlayAttackStrike(_pendingAttackIdx, 0.34f,
                firedType == TelegraphType.RedUnblockable ? AttackMotionStyle.SlideCharge : AttackMotionStyle.HorizontalStrike);

            // Wu Shurui Tiefling Boss Ranged Hellfire 3-Orb Fan OR Shadow-Step Cane Thrust!
            if (enemyId == EnemyId.WuShuruiTieflingBoss)
            {
                float dHero = Vector2.Distance(hero.transform.position, transform.position);
                if (dHero > 2.9f && hellfireOrbSprite != null)
                {
                    // Fires a fan of 3 purple-crimson Tiefling Hellfire Orbs!
                    for (int i = -1; i <= 1; i++)
                    {
                        var orbGo = new GameObject("TieflingHellfireOrb");
                        orbGo.transform.position = transform.position + new Vector3(dir * 0.75f, 1.35f + i * 0.15f, 0f);
                        orbGo.transform.localScale = Vector3.one * 0.56f;
                        var sr = orbGo.AddComponent<SpriteRenderer>();
                        sr.sprite = hellfireOrbSprite;
                        if (additiveVfxMaterial != null) sr.sharedMaterial = additiveVfxMaterial;
                        sr.sortingOrder = SortingOrder.Projectiles;
                        var proj = orbGo.AddComponent<EnemyProjectile2D>();
                        proj.damage = _spec.Damage * 0.65f;
                        proj.gravity = 0f;
                        proj.isArcLob = false;
                        proj.laneY = transform.position.y;
                        proj.velocity = new Vector2(dir * 8.6f, i * 1.35f); // Fans across 3 XY street lanes!
                    }
                    GameFeelDirector.Instance?.EmitFlameEmbers(transform.position + new Vector3(dir * 0.8f, 1.3f, 0f),
                        new Color(0.95f, 0.22f, 0.62f, 0.90f), 8);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + new Vector3(dir * 0.8f, 1.3f, 0f),
                        new Color(0.92f, 0.24f, 0.68f, 0.78f), 1.5f, 0.18f);
                    AudioDirector.Instance?.Play(SfxId.SwingHeavy, 0.15f);
                    return;
                }
                else if (dHero > 2.1f)
                {
                    // Sinister Shadow-Step blink onto hero's Y lane!
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f,
                        new Color(0.75f, 0.20f, 0.85f, 0.85f), 1.8f, 0.18f);
                    float ny = Mathf.Clamp(hero.transform.position.y, StreetBounds.LaneMinY, StreetBounds.LaneMaxY);
                    _rb.position = new Vector2(hero.transform.position.x - dir * 1.45f, ny);
                    transform.position = new Vector3(_rb.position.x, _rb.position.y, 0f);
                }
            }

            // Riot Guard straight Shield-Charge (dodge up/down with W/S!)
            if (enemyId == EnemyId.Guard && firedType == TelegraphType.RedUnblockable)
            {
                _shieldChargeTimer = 0.46f;
                _shieldChargeDir = dir;
                AudioDirector.Instance?.Play(SfxId.Dash, -0.15f);
                GameFeelDirector.Instance?.EmitDustPuff(transform.position, 5);
                return;
            }

            if (firedType == TelegraphType.RedUnblockable || IsMiniBoss)
                _knockVelX = dir * (IsMiniBoss ? 8.8f : 7.2f);

            Color arcCol = firedType == TelegraphType.RedUnblockable
                ? new Color(1f, 0.24f, 0.22f, 0.90f)
                : new Color(1f, 0.84f, 0.25f, 0.88f);
            GameFeelDirector.Instance?.SpawnSlashArc(transform.position + new Vector3(dir * 1.0f, 1.05f, 0f), dir, arcCol, IsMiniBoss ? 1.80f : 1.25f, 0f, isHeavy: IsMiniBoss || firedType == TelegraphType.RedUnblockable);
            if (IsMiniBoss && firedType == TelegraphType.RedUnblockable)
            {
                GameFeelDirector.Instance?.EmitFlameEmbers(transform.position + new Vector3(dir * 1.2f, 0.4f, 0f), new Color(0.95f, 0.20f, 0.55f, 0.9f), 10);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + new Vector3(dir * 1.2f, 0.15f, 0f), new Color(0.95f, 0.24f, 0.62f, 0.78f), 2.5f, 0.24f, flatGround: true);
            }

            AudioDirector.Instance?.Play(IsMiniBoss ? SfxId.SwingHeavy : SfxId.GuardAttack);

            if (Mathf.Abs(hero.transform.position.x - transform.position.x) <= _spec.AttackRange + 0.45f &&
                Mathf.Abs(hero.transform.position.y - transform.position.y) <= StreetBounds.LaneDepthHitTolerance)
            {
                HeroPartyDirector.Instance?.ApplyHeroDamage(_spec.Damage, dir, firedType == TelegraphType.RedUnblockable);
            }
        }

        public void CancelWindup()
        {
            ActiveTelegraph = TelegraphType.None;
            _windupRemaining = 0f;
            if (_alertBadge != null) _alertBadge.enabled = false;
            if (_chargeLaneIndicator != null) _chargeLaneIndicator.enabled = false;
            anim?.CancelAnticipation();
            CombatTokenPool.Release(this);
        }

        public void OnParriedByHero(int heroDir)
        {
            CancelWindup();
            _bossComboFlurryRemaining = 0;
            _attackCooldown = 1.8f;
            ApplyLaunchAndHit(26f, MaxPoise * 0.62f, new Vector2(heroDir * 4.5f, 2.5f), breaksShield: true);
        }

        /// <summary>
        /// Embeds a pneumatic nail into this enemy. Stacking >=2 nails primes them for NAIL DETONATION!
        /// </summary>
        public void EmbedNail(int hitDir, Sprite nailSpr)
        {
            if (IsDead || IsCutscenePuppet) return;
            EmbeddedNails = Mathf.Min(5, EmbeddedNails + 1);
            if (nailSpr != null)
            {
                var nGo = new GameObject("EmbeddedNail");
                nGo.transform.SetParent(transform, false);
                nGo.transform.localPosition = new Vector3(UnityEngine.Random.Range(-0.18f, 0.18f), UnityEngine.Random.Range(0.75f, 1.45f), 0f);
                nGo.transform.localRotation = Quaternion.Euler(0f, 0f, hitDir >= 0 ? -12f : 192f);
                nGo.transform.localScale = Vector3.one * 0.65f;
                var sr = nGo.AddComponent<SpriteRenderer>();
                sr.sprite = nailSpr;
                sr.sortingOrder = SortingOrder.Enemies + 2;
                _stuckNailVisuals.Add(nGo);
            }
        }

        public void TakeHit(float damage, float poiseDmg, int hitDir, bool breaksShield, bool pinBriefly = false)
        {
            ApplyLaunchAndHit(damage, poiseDmg, new Vector2(hitDir * 3.2f, IsAirborne ? 4.8f : 1.4f),
                breaksShield, pinBriefly ? 1.15f : 0f, startBowling: false, canDetonateNails: !pinBriefly);
        }

        public void ApplyWindAmpDebuff(float duration = 6.0f)
        {
            if (IsDead || IsCutscenePuppet) return;
            bool wasActive = HasWindAmpDebuff;
            _windAmpTimer = Mathf.Max(_windAmpTimer, duration);
            if (_windDebuffBadge != null) _windDebuffBadge.enabled = true;
            if (!wasActive)
            {
                GameplayUiEvents.EmitFloatingText(transform.position + new Vector3(-0.95f, 2.55f, 0f),
                    Loc.Get("pop_wind_amp"), new Color(0.32f, 0.96f, 0.80f), 19, 0.60f);
            }
        }

        public void ApplyBleed(float duration = 4.0f, float tickDamage = 12f)
        {
            if (IsDead || IsCutscenePuppet) return;
            // Strictly NON-STACKING: ignore if already bleeding!
            if (IsBleeding) return;
            _bleedTimer = duration;
            _bleedTickTimer = 1.0f;
            _bleedTickDamage = tickDamage;
            if (_bleedBadge != null) _bleedBadge.enabled = true;
            GameplayUiEvents.EmitFloatingText(transform.position + new Vector3(0.95f, 2.55f, 0f),
                Loc.Get("pop_bleed"), new Color(0.96f, 0.24f, 0.32f), 19, 0.60f);
        }

        // Ailisi: instant stun from Luo fully-charged skill (normal foes only, elites/bosses immune)
        public bool ApplyInstantStun(float duration)
        {
            if (IsDead || IsStunImmune || Hp <= 0f) return false;
            _stunHitStacks = 0;
            _stunTimer = Mathf.Max(_stunTimer, duration);
            CancelWindup();
            _shieldChargeTimer = 0f;
            _counterArmorTimer = 0f;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            if (_stunStarsBadge != null) _stunStarsBadge.enabled = true;
            anim?.PlayHurtPose(0.45f);
            GameplayUiEvents.EmitFloatingText(transform.position + Vector3.up * 2.10f,
                Loc.Get("pop_stunned"), new Color(1f, 0.86f, 0.24f), 30, 0.85f);
            return true;
        }

        public void PullToward(Vector3 targetPos, float pullFraction = 0.55f)
        {
            if (IsDead || IsCutscenePuppet || IsMiniBoss) return;
            float clampedX = Mathf.Lerp(transform.position.x, targetPos.x, Mathf.Clamp01(pullFraction));
            float clampedY = Mathf.Lerp(transform.position.y, targetPos.y, Mathf.Clamp01(pullFraction * 0.65f));
            clampedX = Mathf.Clamp(clampedX, 0.9f, StreetBounds.WorldLength - 0.9f);
            clampedY = Mathf.Clamp(clampedY, StreetBounds.LaneMinY, StreetBounds.LaneMaxY);
            _groundY = clampedY;
            transform.position = new Vector3(clampedX, clampedY, 0f);
            if (_rb != null) _rb.position = new Vector2(clampedX, clampedY);
        }

        public void ApplyLaunchAndHit(float damage, float poiseDmg, Vector2 launchVelocity,
            bool breaksShield, float pinDuration = 0f, bool startBowling = false, bool canDetonateNails = true,
            float shieldDamage = 0f, bool addsStunStack = false, bool applyWindAmp = false, bool applyBleed = false,
            Color? hitColor = null, int hitParticles = 0)
        {
            if (IsDead || _awakenedFleeing) return;

            if (IsPacifiedNpc)
                Chapter1StageDirector.Instance?.TriggerGateGuardEncounter();

            int hitDir = launchVelocity.x >= 0f ? 1 : -1;

            // Riot-Shield HP logic: Xia's bare fists (shieldDamage <= 0) deal 0 shield dmg & bounce;
            // Luo's Hammer (shieldDamage > 0) chunks ShieldHp until it shatters!
            bool blockedByShield = false;
            bool hitFromFront = anim != null && hitDir == -anim.Facing;
            bool shieldCoversHit = IsTutorialShieldGuard || (hitFromFront && !IsDazed && !IsAirborne);
            // v44: hit taken on the raised shield. Reaction is a
            // brace (shield stays up), not the hurt clip; no blood,
            // no leg sparks, no whole-body flash behind the shield.
            bool shieldBraceHit = ShieldIntact && shieldCoversHit && shieldDamage > 0f && !breaksShield;
            if (ShieldIntact && shieldCoversHit)
            {
                if (breaksShield || shieldDamage > 0f)
                {
                    float sDmg = breaksShield ? ShieldHp : shieldDamage;
                    ShieldHp = Mathf.Max(0f, ShieldHp - sDmg);
                    damage *= 0.30f;
                    if (ShieldHp <= 0f)
                    {
                        anim?.SetAlternateForm(true); // Switch to GuardBroken sprites automatically when present!
                        poiseDmg *= 1.35f;
                        _hurtStaggerTimer = 0.65f;
                        AudioDirector.Instance?.Play(SfxId.ShieldBreak, 0.05f, transform.position.x);
                        Camera.main?.GetComponent<ParallaxCameraRig2D>()?.TriggerFocusZoom(-0.22f, 0.25f);
                        GameFeelDirector.Instance?.SpawnShieldBreakBurst(transform.position + Vector3.up * 0.95f);
                        GameFeelDirector.Instance?.SpawnHitImpact(transform.position + new Vector3(-hitDir * 0.45f, 1.1f, 0f), hitDir, new Color(0.55f, 0.92f, 1f, 1f), isHeavy: true, isCrit: true);
                        GameFeelDirector.Instance?.EmitElectricBurst(transform.position + Vector3.up * 1.1f, new Color(0.48f, 0.94f, 1f, 1f), 12);
                        GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(0.55f, 0.92f, 1f, 0.80f), 2.2f, 0.24f);
                        GameplayUiEvents.EmitFloatingText(transform.position + new Vector3(0f, 2.60f, 0f), Loc.Get("pop_shield_break"), new Color(1f, 0.88f, 0.24f), 26, 0.65f);
                        Chapter1StageDirector.Instance?.NotifyShieldBroken();
                    }
                    else
                    {
                        // v44: contact feedback lives at the hammer/
                        // shield contact point (arc burst). No sparks
                        // at the legs, no whole-body flash.
                        AudioDirector.Instance?.Play(SfxId.HitShield);
                        GameplayUiEvents.EmitFloatingText(transform.position + new Vector3(hitDir * 0.95f, 2.30f, 0f),
                            $"-{Mathf.RoundToInt(sDmg)} {Loc.Get("pop_shield_dmg")}", new Color(0.32f, 0.86f, 1f), 26, 0.65f);
                    }
                }
                else
                {
                    blockedByShield = true;
                    damage = 0f;
                    poiseDmg = 0f;
                    launchVelocity = Vector2.zero;
                    _attackCooldown = Mathf.Min(_attackCooldown, 0.22f);
                    AudioDirector.Instance?.Play(SfxId.ShieldBlock);
                    GameFeelDirector.Instance?.EmitElectricBurst(transform.position + Vector3.up * 1.1f, new Color(0.48f, 0.94f, 1f, 1f), 6);
                    GameFeelDirector.Instance?.EmitDirectionalSparks(transform.position + new Vector3(-hitDir * 0.45f, 1.1f, 0f), -hitDir, new Color(0.55f, 0.92f, 1f, 1f), 8);
                    anim?.TriggerFlash(new Color(0.55f, 0.88f, 1f, 1f), 0.12f);
                    GameplayUiEvents.EmitFloatingText(transform.position + new Vector3(hitDir * 0.95f, 2.30f, 0f), Loc.Get("pop_blocked"), new Color(0.55f, 0.92f, 1f), 20, 0.60f);
                    HeroPartyDirector.Instance?.NotifyGuardBlockedLightHit();
                    Chapter1StageDirector.Instance?.NotifyShieldBlockedHero();
                }
            }

            if (IsDazed) damage *= 1.35f;
            if (IsAirborne) damage *= 1.15f; // Air-juggle bonus!
            // V28 Team-Wide Wind Vulnerability (+25% damage from ALL allies!)
            if (HasWindAmpDebuff && !blockedByShield)
                damage *= WindAmpMultiplier;

            // Natural RPG variance (±6%) + Crit roll (8% base, 18% when dazed or shield-breaker -> 1.45x). Round ONCE!
            bool isCrit = false;
            if (!blockedByShield && damage >= 1f)
            {
                float variance = UnityEngine.Random.Range(0.94f, 1.06f);
                float critChance = (IsDazed || breaksShield) ? 0.18f : 0.08f;
                isCrit = UnityEngine.Random.value < critChance;
                damage *= variance * (isCrit ? 1.45f : 1.0f);
            }
            int finalRoundedDmg = (!blockedByShield && damage >= 0.5f) ? Mathf.Max(1, Mathf.RoundToInt(damage)) : Mathf.RoundToInt(damage);

            TakeRawDamageOnly(finalRoundedDmg, poiseDmg);
            if (IsTutorialShieldGuard && ShieldHp > 0f)
                Hp = Mathf.Max(MaxHp * 0.75f, Hp);
            if (!blockedByShield && finalRoundedDmg >= 1)
            {
                Color popCol = isCrit ? new Color(1f, 0.78f, 0.18f) : (breaksShield ? new Color(1f, 0.88f, 0.34f) : Color.white);
                int popSize = isCrit ? 28 : (breaksShield ? 24 : 19);
                string popTxt = isCrit ? $"{finalRoundedDmg}!" : finalRoundedDmg.ToString();
                // Offset beside/above the body so numbers never cover the character.
                GameplayUiEvents.EmitFloatingText(
                    transform.position + new Vector3(hitDir * 0.95f, 2.05f, 0f),
                    popTxt,
                    popCol,
                    popSize, isCrit ? 0.55f : 0.45f);
            }

            if (pinDuration > 0f && !blockedByShield)
                _pinTimer = Mathf.Max(_pinTimer, pinDuration);

            // Mini-boss resists extreme sky-launch unless dazed or shield-broken, keeping boss fights grounded & intense
            if (IsMiniBoss && !IsDazed)
                launchVelocity *= 0.35f;
            if (shieldBraceHit)
                launchVelocity = new Vector2(launchVelocity.x * 0.45f, 0f);

            // Active combat super-armor:
            // - Boss Wu Shurui permanently resists light-attack stunlock unless dazed or hit by shield-breaker.
            // - Active windup cannot be interrupted by flat light attacks (use Gold Parry, Daze, or Ultimate!).
            // - Anti-stunlock counter-armor activates after 3 hits (Guard: 2 hits).
            bool windupArmor = ActiveTelegraph != TelegraphType.None && !IsDazed && !breaksShield;
            bool hyperArmor = blockedByShield
                              || _counterArmorTimer > 0f
                              || windupArmor
                              || (IsMiniBoss && !IsDazed && !breaksShield)
                              || (ActiveTelegraph == TelegraphType.RedUnblockable && Poise < MaxPoise);

            if (!hyperArmor && Hp > 0f)
            {
                CancelWindup();
                _staggerResetTimer = 1.6f;
                _consecutiveStaggers++;
                int staggerLimit = (enemyId == EnemyId.Guard) ? 3 : 4;
                if (!IsMiniBoss && !IsDazed && _consecutiveStaggers >= staggerLimit)
                {
                    _consecutiveStaggers = 0;
                    _counterArmorTimer = 2.0f;
                    _attackCooldown = 0.08f;
                    anim?.TriggerFlash(new Color(1f, 0.94f, 0.65f, 1f), 0.18f);
                }
                else
                {
                    _hurtStaggerTimer = 0.28f;
                    // Air-Recovery Tech: prevent infinite air-juggle after 2 mid-air hits!
                    if (IsAirborne && !IsMiniBoss)
                    {
                        _airJuggleHits++;
                        if (_airJuggleHits >= 2)
                        {
                            _airJuggleHits = 0;
                            _counterArmorTimer = 1.8f;
                            _attackCooldown = 0.12f;
                            _knockVelX = -hitDir * 4.5f;
                            _verticalVel = -9.5f;
                            anim?.TriggerFlash(new Color(1f, 0.94f, 0.65f, 1f), 0.18f);
                        }
                        else
                        {
                            _knockVelX = launchVelocity.x;
                            _verticalVel = Mathf.Max(4.5f, launchVelocity.y);
                            Altitude = Mathf.Max(Altitude, 0.05f);
                            if (shieldBraceHit) anim?.PlayShieldBracePose(0.24f);
                            else anim?.PlayHurtPose(0.24f);
                        }
                    }
                    else
                    {
                        _knockVelX = launchVelocity.x;
                        if (launchVelocity.y > 1.8f)
                        {
                            _verticalVel = launchVelocity.y;
                            Altitude = Mathf.Max(Altitude, 0.05f);
                        }
                        // Bowling/wall-bounce disabled in V15
                        if (shieldBraceHit) anim?.PlayShieldBracePose(0.24f);
                        else anim?.PlayHurtPose(0.24f);
                    }
                }
            }
            else if (!blockedByShield && !shieldBraceHit)
            {
                anim?.TriggerFlash(new Color(1f, 0.78f, 0.62f, 1f), 0.08f);
            }

            if (!blockedByShield && !shieldBraceHit)
            {
                anim?.TriggerFlash(new Color(1.8f, 1.7f, 1.5f, 1f), 0.05f); // overbright white flash
                GameFeelDirector.Instance?.SpawnHitImpact(
                    transform.position + new Vector3(-hitDir * 0.45f, 1.05f, 0f),
                    hitDir,
                    isCrit ? new Color(1f, 0.88f, 0.24f, 1f) : (hitColor ?? new Color(1f, 0.78f, 0.30f, 1f)),
                    isHeavy: breaksShield,
                    isCrit: isCrit,
                    particleCount: hitParticles);
                if (isCrit)
                    GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopLight);
            }
            // No blood spray behind an intact riot shield; blood
            // only when the body itself is hit.
            if (!shieldBraceHit && (!ShieldIntact || breaksShield || !shieldCoversHit))
                GameFeelDirector.Instance?.SpawnBloodBurst(transform.position + Vector3.up * 0.95f, hitDir, 4, _groundY + 0.04f);

            if (Hp <= 0f)
            {
                BreakTranceAndDefeat(hitDir);
                return;
            }

            // Boss Phase 2 Enrage & Guard Reinforcements at 55% HP!
            if (IsMiniBoss && !_bossEnraged && Hp <= MaxHp * 0.55f)
            {
                _bossEnraged = true;
                GameFeelDirector.Instance?.EmitFlameEmbers(transform.position + Vector3.up * 1.1f, new Color(0.95f, 0.22f, 0.62f, 0.95f), 14);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.1f, new Color(0.95f, 0.22f, 0.62f, 0.80f), 3.4f, 0.30f);
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("boss_taunt_2"), new Color(1f, 0.48f, 0.82f));
                if (!_bossSummonedGuards)
                {
                    _bossSummonedGuards = true;
                    Chapter1StageDirector.Instance?.SpawnBossReinforcements();
                }
            }

            // V28 Apply Wind Amp / Non-Stacking Bleed after hit connects
            if (!blockedByShield && Hp > 0f)
            {
                if (applyWindAmp) ApplyWindAmpDebuff(6.0f);
                if (applyBleed) ApplyBleed(4.0f, 12f);
            }

            // V26 3-Hit Hammer Stun Accumulation (normal enemies only; NEVER stacks/refreshes while stunned!)
            if (addsStunStack && !blockedByShield && Hp > 0f && !IsStunImmune && !IsStunned)
            {
                _stunHitStacks++;
                _stunStackDecayTimer = 5.0f;
                if (_stunHitStacks >= 3)
                {
                    _stunHitStacks = 0;
                    _stunTimer = 2.6f;
                    CancelWindup();
                    _shieldChargeTimer = 0f;
                    _counterArmorTimer = 0f;
                    if (_rb != null) _rb.linearVelocity = Vector2.zero;
                    if (_stunStarsBadge != null) _stunStarsBadge.enabled = true;
                    if (ShieldIntact) anim?.PlayShieldBracePose(0.45f);
                    else anim?.PlayHurtPose(0.45f);
                    GameplayUiEvents.EmitFloatingText(transform.position + Vector3.up * 2.10f,
                        Loc.Get("pop_stunned"), new Color(1f, 0.86f, 0.24f), 30, 0.85f);
                }
            }

            // Poise Daze/Stun removed in V16 (zero yellow halo, zero bell stun chime!)

            UpdateOverheadBars();
        }

        private void TakeRawDamageOnly(float damage, float poiseDmg)
        {
            Hp = Mathf.Max(0f, Hp - damage);
            Poise = Mathf.Min(MaxPoise, Poise + poiseDmg);
        }

        private void TriggerNailDetonation(int hitDir)
        {
            EmbeddedNails = 0;
            TotalNailDetonations++;
            foreach (var n in _stuckNailVisuals)
                if (n != null) Destroy(n);
            _stuckNailVisuals.Clear();

            AudioDirector.Instance?.Play(SfxId.ShieldBreak, 0.10f);
            GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopFinisher);
            GameFeelDirector.Instance?.TriggerShake(0.28f, 0.24f);
            GameFeelDirector.Instance?.SpawnHitImpact(transform.position + Vector3.up * 1.0f, hitDir, new Color(1f, 0.86f, 0.24f, 1f), isHeavy: true, isCrit: true);
            GameFeelDirector.Instance?.EmitFlameEmbers(transform.position + Vector3.up * 1.0f, new Color(1f, 0.62f, 0.18f, 0.95f), 10);
            GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(1f, 0.88f, 0.22f, 0.82f), 3.2f, 0.26f);
            HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_nail_blast"), new Color(1f, 0.88f, 0.24f));

            // Splash armor-shatter shockwave to nearby enemies!
            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var other = ActiveEnemies[i];
                if (other == null || other == this || other.IsDead) continue;
                if (Vector2.Distance(other.transform.position, transform.position) <= 3.3f)
                    other.ApplyLaunchAndHit(28f, 42f, new Vector2(hitDir * 7.5f, 5.5f), breaksShield: true, canDetonateNails: false);
            }
        }

        private void UpdateOverheadBars()
        {
            if (_hudRoot == null || IsMiniBoss) return;
            float hpFrac = MaxHp > 0f ? Mathf.Clamp01(Hp / MaxHp) : 0f;
            float shieldFrac = MaxShieldHp > 0f ? Mathf.Clamp01(ShieldHp / MaxShieldHp) : 0f;
            bool hasShieldBar = MaxShieldHp > 0f && ShieldHp > 0f;
            bool shouldShow = !IsDead && !IsPacifiedNpc && (hpFrac < 0.999f || hasShieldBar);
            if (_hudRoot.gameObject.activeSelf != shouldShow)
                _hudRoot.gameObject.SetActive(shouldShow);
            if (!shouldShow) return;

            float w = 0.80f;
            if (_hpFill != null)
            {
                _hpFill.localScale = new Vector3(w * hpFrac, 0.055f, 1f);
                _hpFill.localPosition = new Vector3(-w * 0.5f * (1f - hpFrac), 0f, 0f);
            }
            if (_shieldBg != null) _shieldBg.gameObject.SetActive(hasShieldBar);
            if (_shieldFill != null)
            {
                _shieldFill.gameObject.SetActive(hasShieldBar);
                if (hasShieldBar)
                {
                    _shieldFill.localScale = new Vector3(w * shieldFrac, 0.044f, 1f);
                    _shieldFill.localPosition = new Vector3(-w * 0.5f * (1f - shieldFrac), -0.075f, 0f);
                }
            }
        }

        private void BreakTranceAndDefeat(int hitDir)
        {
            IsDead = true;
            ActiveEnemies.Remove(this);
            CancelWindup();

            if (_hudRoot != null) _hudRoot.gameObject.SetActive(false);
            if (_stunStarsBadge != null) _stunStarsBadge.enabled = false;
            if (_windDebuffBadge != null) _windDebuffBadge.enabled = false;
            if (_bleedBadge != null) _bleedBadge.enabled = false;
            _windAmpTimer = 0f;
            _bleedTimer = 0f;
            _stunTimer = 0f;
            _stunHitStacks = 0;
            if (_dazeRing != null) _dazeRing.enabled = false;
            foreach (var n in _stuckNailVisuals)
                if (n != null) Destroy(n);

            // Clean comic slash pop on defeat (NO floating bell clutter!)
            GameFeelDirector.Instance?.SpawnSlashArc(transform.position + Vector3.up * 1.25f, hitDir >= 0 ? 1 : -1,
                new Color(1f, 0.84f, 0.32f, 0.90f), IsMiniBoss ? 1.9f : 1.15f, 25f, isHeavy: IsMiniBoss);

            AudioDirector.Instance?.Play(IsMiniBoss ? SfxId.CheckpointBell : SfxId.EnemyDown);
            GameFeelDirector.Instance?.TriggerHitstop(IsMiniBoss ? CombatTuning.HitstopFinisher : CombatTuning.HitstopHeavy);
            GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.4f, new Color(1f, 0.88f, 0.30f, 0.96f), IsMiniBoss ? 4.0f : 2.2f, 0.30f);

            if (IsMiniBoss)
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_trance_broken"), new Color(1f, 0.90f, 0.32f));

            OnDefeated?.Invoke(this);

            // Citizens awaken from the bronze bell's trance and hurriedly flee off-screen!
            if (_col != null) _col.enabled = false;
            _rb.gravityScale = 0f;
            _rb.linearVelocity = Vector2.zero;
            transform.position = new Vector3(transform.position.x, _groundY, 0f);
            _awakenedFleeing = true;
            _fleeDir = hitDir >= 0 ? 1 : -1;
            _fleeTimer = IsMiniBoss ? 1.1f : 0.75f;
            if (IsMiniBoss)
                anim?.PlayHurtPose(1.2f); // Mini-boss reels back in shock as his trance shatters!
        }
    }

    public static class Texture2DSpriteCache
    {
        private static Sprite _white;
        public static Sprite WhiteSquare
        {
            get
            {
                if (_white == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var cols = new Color[16];
                    for (int i = 0; i < 16; i++) cols[i] = Color.white;
                    tex.SetPixels(cols);
                    tex.Apply();
                    _white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                }
                return _white;
            }
        }
    }
}
