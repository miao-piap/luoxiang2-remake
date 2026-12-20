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
    /// - Patrol Captain Mini-Boss Phase 2 fury + Bronze Bell Shatter & Awakened Citizen flee animation!
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class EnemyActor2D : MonoBehaviour
    {
        public static readonly List<EnemyActor2D> ActiveEnemies = new List<EnemyActor2D>();

        public EnemyId enemyId;
        public CharacterAnimator2D anim;
        public Sprite mealBoxSprite;
        public Sprite ringSprite;
        public Sprite circleSprite;
        public Sprite bellIntactSprite;
        public Sprite bellShatterSprite;
        public Sprite parryGlintSprite;
        public Sprite nailStuckSprite;
        public Sprite hellfireOrbSprite;
        public Material additiveVfxMaterial;

        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float Poise { get; private set; }
        public float MaxPoise { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsDazed => _dazeTimer > 0f;
        public bool IsPinned => _pinTimer > 0f;
        public bool IsAirborne => transform.position.y > _groundY + 0.16f;
        public bool IsMiniBoss => _spec != null && _spec.IsMiniBoss;
        public bool ShieldIntact { get; private set; }
        public bool ChainConsumed { get; private set; }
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
        private float _auraBuffTimer;
        private float _groundY;
        private bool _bossEnraged;
        private bool _bossSummonedGuards;
        private int _bossComboFlurryRemaining;
        private int _consecutiveStaggers;
        private int _airJuggleHits;
        private float _staggerResetTimer;
        private float _counterArmorTimer;
        private bool _awakenedFleeing;
        private float _fleeTimer;
        private int _fleeDir = 1;

        private Transform _hudRoot;
        private Transform _hpFill;
        private Transform _poiseFill;
        private SpriteRenderer _telegraphRing;
        private SpriteRenderer _dazeRing;
        private SpriteRenderer _bellBadgeRenderer;
        private readonly List<GameObject> _stuckNailVisuals = new List<GameObject>();
        private readonly HashSet<EnemyActor2D> _bowledVictimsThisFlight = new HashSet<EnemyActor2D>();

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.freezeRotation = true;
            _rb.gravityScale = 3.0f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _groundY = transform.position.y;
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
            _spec = CombatCatalog.GetEnemy(enemyId);
            MaxHp = Hp = _spec.MaxHp;
            MaxPoise = _spec.MaxPoise;
            Poise = 0f;
            ShieldIntact = _spec.HasFrontShield;
            _attackCooldown = UnityEngine.Random.Range(0.25f, 0.65f);
            if (anim != null) anim.SetGroundReferenceY(_groundY);
            BuildOverheadBars();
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
                _hudRoot.gameObject.SetActive(false); // Hidden cleanly until damaged!
            }

            if (parryGlintSprite != null)
            {
                var tgGo = new GameObject("TelegraphFlash");
                tgGo.transform.SetParent(transform, false);
                tgGo.transform.localPosition = new Vector3(0.15f, 1.18f, 0f);
                _telegraphRing = tgGo.AddComponent<SpriteRenderer>();
                _telegraphRing.sprite = parryGlintSprite;
                if (additiveVfxMaterial != null) _telegraphRing.sharedMaterial = additiveVfxMaterial;
                _telegraphRing.sortingOrder = SortingOrder.TelegraphBadges + 3;
                _telegraphRing.enabled = false;
            }
            if (ringSprite != null)
            {
                var dzGo = new GameObject("DazeHalo");
                dzGo.transform.SetParent(transform, false);
                dzGo.transform.localPosition = new Vector3(0f, 2.28f, 0f);
                _dazeRing = dzGo.AddComponent<SpriteRenderer>();
                _dazeRing.sprite = ringSprite;
                if (additiveVfxMaterial != null) _dazeRing.sharedMaterial = additiveVfxMaterial;
                _dazeRing.sortingOrder = SortingOrder.TelegraphBadges - 1;
                _dazeRing.color = new Color(1f, 0.86f, 0.34f, 0.48f);
                _dazeRing.enabled = false;
            }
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

            if (IsDead) return;

            _attackCooldown -= dt;
            _auraBuffTimer -= dt;
            if (_pinTimer > 0f) _pinTimer -= dt;
            if (_hurtStaggerTimer > 0f) _hurtStaggerTimer -= dt;
            if (_counterArmorTimer > 0f) _counterArmorTimer -= dt;
            if (_staggerResetTimer > 0f)
            {
                _staggerResetTimer -= dt;
                if (_staggerResetTimer <= 0f) _consecutiveStaggers = 0;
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

            // Dazed Stun Window
            if (_dazeTimer > 0f)
            {
                _dazeTimer -= dt;
                CancelWindup();
                if (!IsAirborne)
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.85f, _rb.linearVelocity.y);
                if (_dazeRing != null)
                {
                    _dazeRing.enabled = true;
                    float pulse = 0.14f + 0.03f * Mathf.Sin(Time.time * 9f);
                    _dazeRing.transform.localScale = new Vector3(pulse, 0.06f, 1f);
                }
                if (_dazeTimer <= 0f)
                {
                    Poise = 0f;
                    ChainConsumed = false;
                    if (_dazeRing != null) _dazeRing.enabled = false;
                }
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, _spec.MoveSpeed, !IsAirborne, dt);
                return;
            }

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero == null)
            {
                anim?.TickLocomotion(0f, _spec.MoveSpeed, !IsAirborne, dt);
                return;
            }

            // Airborne juggle physics: keep enemy suspended slightly longer when hit mid-air!
            if (IsAirborne || _hurtStaggerTimer > 0f || IsPinned)
            {
                if (!IsAirborne)
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.86f, _rb.linearVelocity.y);
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, _spec.MoveSpeed, !IsAirborne, dt);
                return;
            }

            float dx = hero.transform.position.x - transform.position.x;
            float dist = Mathf.Abs(dx);
            int dirToHero = dx >= 0f ? 1 : -1;

            // Dancer cheer aura: rallies nearby tranced allies
            if (enemyId == EnemyId.Dancer && _auraBuffTimer <= 0f)
            {
                _auraBuffTimer = 3.2f;
                foreach (var ally in ActiveEnemies)
                {
                    if (ally != null && !ally.IsDead && Vector2.Distance(ally.transform.position, transform.position) < 4.5f)
                        ally._attackCooldown = Mathf.Min(ally._attackCooldown, 0.35f);
                }
            }

            // Active Telegraph Windup
            if (ActiveTelegraph != TelegraphType.None)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _windupRemaining -= dt;
                UpdateTelegraphVisual();
                if (_windupRemaining <= 0f)
                    ExecuteAttack(hero, dirToHero);
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, _spec.MoveSpeed, true, dt);
                return;
            }

            anim?.SetFacing(dirToHero);

            float speedMul = _bossEnraged ? 1.25f : 1f;
            float vx = 0f;
            if (dist > _spec.PreferredRange + 0.25f && dist < 15f)
                vx = dirToHero * _spec.MoveSpeed * speedMul;
            else if (_spec.ThrowsProjectiles && dist < 2.3f)
                vx = -dirToHero * (_spec.MoveSpeed * 0.72f);

            _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);

            if (dist <= _spec.AttackRange && _attackCooldown <= 0f && CombatTokenPool.TryAcquire(this))
                BeginWindup(dist);

            UpdateOverheadBars();
            anim?.TickLocomotion(vx, _spec.MoveSpeed, true, dt);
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
                if (doRedInfernal)
                    anim?.PlayAttackPose(_windupRemaining, useSecondaryPose: true, 25f, 45f);
            }
            else if (enemyId == EnemyId.Delivery && distToHero > 2.8f)
            {
                ActiveTelegraph = TelegraphType.GoldParry;
                _windupRemaining = CombatTuning.YellowWindup;
            }
            else
            {
                ActiveTelegraph = _spec.PrimaryTelegraph;
                _windupRemaining = ActiveTelegraph == TelegraphType.RedUnblockable
                    ? CombatTuning.RedWindup
                    : CombatTuning.YellowWindup;
            }
            UpdateTelegraphVisual();
            if (ActiveTelegraph == TelegraphType.GoldParry)
                AudioDirector.Instance?.Play(SfxId.ParryClang, 0.28f);
            else if (ActiveTelegraph == TelegraphType.RedUnblockable)
                AudioDirector.Instance?.Play(SfxId.SwingHeavy, -0.22f);
            Chapter1StageDirector.Instance?.NotifyEnemyWindupStarted(this);
        }

        private void UpdateTelegraphVisual()
        {
            if (_telegraphRing == null) return;
            if (ActiveTelegraph == TelegraphType.None)
            {
                _telegraphRing.enabled = false;
                return;
            }
            _telegraphRing.enabled = true;
            bool gold = ActiveTelegraph == TelegraphType.GoldParry;
            _telegraphRing.color = gold
                ? new Color(1f, 0.84f, 0.18f, 0.96f)
                : new Color(1f, 0.20f, 0.22f, 0.96f);

            float total = gold ? CombatTuning.YellowWindup : CombatTuning.RedWindup;
            float frac = Mathf.Clamp01(_windupRemaining / total);
            float sc = Mathf.Lerp(0.45f, 0.25f, frac);
            _telegraphRing.transform.localScale = Vector3.one * sc;
            _telegraphRing.transform.localRotation = Quaternion.Euler(0f, 0f, (1f - frac) * 90f);
            anim?.TriggerFlash(gold ? new Color(1f, 0.90f, 0.48f, 1f) : new Color(1f, 0.42f, 0.42f, 1f), 0.06f);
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
            anim?.PlayAttackPose(0.32f, useSecondaryPose: firedType == TelegraphType.RedUnblockable);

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
                        proj.gravity = 1.2f; // Flat fast arcane trajectory!
                        proj.floorY = _groundY + 0.05f;
                        proj.velocity = new Vector2(dir * 8.6f, 0.8f + i * 1.65f);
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
                    // Sinister Shadow-Step blink right in front of the hero!
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f,
                        new Color(0.75f, 0.20f, 0.85f, 0.85f), 1.8f, 0.18f);
                    transform.position = new Vector3(hero.transform.position.x - dir * 1.45f, _groundY, 0f);
                }
            }

            if (enemyId == EnemyId.Delivery && Vector2.Distance(hero.transform.position, transform.position) > 2.4f && mealBoxSprite != null)
            {
                var boxGo = new GameObject("MealBoxProjectile");
                boxGo.transform.position = transform.position + new Vector3(dir * 0.55f, 1.15f, 0f);
                boxGo.transform.localScale = Vector3.one * 0.85f;
                var sr = boxGo.AddComponent<SpriteRenderer>();
                sr.sprite = mealBoxSprite;
                sr.sortingOrder = SortingOrder.Projectiles;
                var proj = boxGo.AddComponent<EnemyProjectile2D>();
                proj.damage = _spec.Damage;
                proj.floorY = _groundY + 0.08f;
                float dx = hero.transform.position.x - transform.position.x;
                proj.velocity = new Vector2(Mathf.Clamp(dx * 1.35f, -7.5f, 7.5f), 4.2f);
                AudioDirector.Instance?.Play(SfxId.SwingLight);
                return;
            }

            if (firedType == TelegraphType.RedUnblockable || IsMiniBoss)
                _rb.linearVelocity = new Vector2(dir * (IsMiniBoss ? 8.8f : 7.2f), _rb.linearVelocity.y);

            Color arcCol = firedType == TelegraphType.RedUnblockable
                ? new Color(1f, 0.24f, 0.22f, 0.90f)
                : new Color(1f, 0.84f, 0.25f, 0.88f);
            GameFeelDirector.Instance?.SpawnSlashArc(transform.position + new Vector3(dir * 1.0f, 1.05f, 0f), dir, arcCol, IsMiniBoss ? 1.80f : 1.25f, 0f, isHeavy: IsMiniBoss || firedType == TelegraphType.RedUnblockable);
            if (IsMiniBoss && firedType == TelegraphType.RedUnblockable)
            {
                GameFeelDirector.Instance?.EmitFlameEmbers(transform.position + new Vector3(dir * 1.2f, 0.4f, 0f), new Color(0.95f, 0.20f, 0.55f, 0.9f), 10);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + new Vector3(dir * 1.2f, 0.15f, 0f), new Color(0.95f, 0.24f, 0.62f, 0.78f), 2.5f, 0.24f, flatGround: true);
            }

            AudioDirector.Instance?.Play(SfxId.SwingHeavy);

            if (Mathf.Abs(hero.transform.position.x - transform.position.x) <= _spec.AttackRange + 0.45f &&
                Mathf.Abs(hero.transform.position.y - transform.position.y) <= 1.45f)
            {
                HeroPartyDirector.Instance?.ApplyHeroDamage(_spec.Damage, dir, firedType == TelegraphType.RedUnblockable);
            }
        }

        public void CancelWindup()
        {
            ActiveTelegraph = TelegraphType.None;
            _windupRemaining = 0f;
            if (_telegraphRing != null) _telegraphRing.enabled = false;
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
            if (IsDead) return;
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

        public void ApplyLaunchAndHit(float damage, float poiseDmg, Vector2 launchVelocity,
            bool breaksShield, float pinDuration = 0f, bool startBowling = false, bool canDetonateNails = true)
        {
            if (IsDead || _awakenedFleeing) return;

            int hitDir = launchVelocity.x >= 0f ? 1 : -1;

            // 1. Cross-Weapon Synergy: NAIL DETONATION!
            if (canDetonateNails && EmbeddedNails >= CombatTuning.NailsForDetonation && breaksShield)
            {
                TriggerNailDetonation(hitDir);
                damage += 40f;
                poiseDmg += 55f;
            }

            // 2. Front Riot-Shield logic: blocks light hits cleanly with zero stagger & instant counter-windup!
            bool blockedByShield = false;
            bool hitFromFront = anim != null && hitDir == -anim.Facing;
            if (ShieldIntact && hitFromFront && !IsDazed && !IsAirborne)
            {
                if (breaksShield)
                {
                    ShieldIntact = false;
                    poiseDmg *= 1.35f;
                    AudioDirector.Instance?.Play(SfxId.ShieldBreak);
                    Camera.main?.GetComponent<ParallaxCameraRig2D>()?.TriggerFocusZoom(-0.22f, 0.25f);
                    GameFeelDirector.Instance?.SpawnHitImpact(transform.position + Vector3.up * 1.1f, hitDir, new Color(0.55f, 0.92f, 1f, 1f), isHeavy: true, isCrit: true);
                    GameFeelDirector.Instance?.EmitElectricBurst(transform.position + Vector3.up * 1.1f, new Color(0.48f, 0.94f, 1f, 1f), 12);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(0.55f, 0.92f, 1f, 0.80f), 2.2f, 0.24f);
                    GameplayUiEvents.EmitFloatingText(transform.position + Vector3.up * 1.85f, Loc.Get("pop_shield_break"), new Color(1f, 0.88f, 0.24f), 32, 0.72f);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_shield_break"), new Color(0.45f, 0.95f, 1f));
                    Chapter1StageDirector.Instance?.NotifyShieldBroken();
                }
                else
                {
                    blockedByShield = true;
                    damage *= 0.10f;
                    poiseDmg *= 0.10f;
                    launchVelocity = Vector2.zero;
                    _attackCooldown = Mathf.Min(_attackCooldown, 0.12f);
                    AudioDirector.Instance?.Play(SfxId.HitShield);
                    GameFeelDirector.Instance?.EmitElectricBurst(transform.position + Vector3.up * 1.1f, new Color(0.48f, 0.94f, 1f, 1f), 6);
                    GameFeelDirector.Instance?.EmitDirectionalSparks(transform.position + Vector3.up * 1.1f, -hitDir, new Color(0.55f, 0.92f, 1f, 1f), 8);
                    anim?.TriggerFlash(new Color(0.55f, 0.88f, 1f, 1f), 0.12f);
                    GameplayUiEvents.EmitFloatingText(transform.position + Vector3.up * 1.78f, Loc.Get("pop_blocked"), new Color(0.55f, 0.92f, 1f), 24, 0.78f);
                    HeroPartyDirector.Instance?.NotifyGuardBlockedLightHit();
                    Chapter1StageDirector.Instance?.NotifyShieldBlockedHero();
                }
            }

            if (IsDazed) damage *= 1.35f;
            if (IsAirborne) damage *= 1.15f; // Air-juggle bonus!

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
            if (!blockedByShield && finalRoundedDmg >= 1)
            {
                Color popCol = isCrit ? new Color(1f, 0.78f, 0.18f) : (breaksShield ? new Color(1f, 0.88f, 0.34f) : Color.white);
                int popSize = isCrit ? 34 : (breaksShield ? 28 : 22);
                string popTxt = isCrit ? $"{finalRoundedDmg}!" : finalRoundedDmg.ToString();
                GameplayUiEvents.EmitFloatingText(
                    transform.position + Vector3.up * 1.55f,
                    popTxt,
                    popCol,
                    popSize, isCrit ? 0.68f : 0.55f);
            }

            if (pinDuration > 0f && !blockedByShield)
                _pinTimer = Mathf.Max(_pinTimer, pinDuration);

            // Mini-boss resists extreme sky-launch unless dazed or shield-broken, keeping boss fights grounded & intense
            if (IsMiniBoss && !IsDazed)
                launchVelocity *= 0.35f;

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
                            _rb.linearVelocity = new Vector2(-hitDir * 4.5f, -9.5f);
                            anim?.TriggerFlash(new Color(1f, 0.94f, 0.65f, 1f), 0.18f);
                        }
                        else
                        {
                            if (launchVelocity.y < 4.5f) launchVelocity.y = 4.5f;
                            _rb.linearVelocity = launchVelocity;
                            anim?.PlayHurtPose(0.24f);
                        }
                    }
                    else
                    {
                        _rb.linearVelocity = launchVelocity;
                        if (startBowling || Mathf.Abs(launchVelocity.x) >= 10.5f)
                        {
                            _bowlingTimer = 0.85f;
                            _wallBouncedThisFlight = false;
                            _bowledVictimsThisFlight.Clear();
                        }
                        anim?.PlayHurtPose(0.24f);
                    }
                }
            }
            else if (!blockedByShield)
            {
                anim?.TriggerFlash(new Color(1f, 0.78f, 0.62f, 1f), 0.08f);
            }

            if (!blockedByShield)
            {
                GameFeelDirector.Instance?.SpawnHitImpact(
                    transform.position + Vector3.up * 1.05f,
                    hitDir,
                    isCrit ? new Color(1f, 0.88f, 0.24f, 1f) : new Color(1f, 0.78f, 0.30f, 1f),
                    isHeavy: breaksShield,
                    isCrit: isCrit);
                if (isCrit)
                    GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopLight);
            }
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

            if (!IsDazed && Poise >= MaxPoise)
            {
                _dazeTimer = CombatTuning.DazeDuration;
                CancelWindup();
                AudioDirector.Instance?.Play(SfxId.CheckpointBell, 0.12f);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(1f, 0.84f, 0.22f, 0.95f), 2.5f, 0.28f);
                OnEnteredDaze?.Invoke(this);
            }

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
            bool shouldShow = hpFrac < 0.999f && !IsDead;
            if (_hudRoot.gameObject.activeSelf != shouldShow)
                _hudRoot.gameObject.SetActive(shouldShow);
            if (!shouldShow) return;

            float w = 0.80f;
            if (_hpFill != null)
            {
                _hpFill.localScale = new Vector3(w * hpFrac, 0.055f, 1f);
                _hpFill.localPosition = new Vector3(-w * 0.5f * (1f - hpFrac), 0f, 0f);
            }
        }

        private void BreakTranceAndDefeat(int hitDir)
        {
            IsDead = true;
            ActiveEnemies.Remove(this);
            CancelWindup();

            if (_hudRoot != null) _hudRoot.gameObject.SetActive(false);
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
                anim?.PlayHurtPose(1.2f); // Captain drops to his knees holding his head as his trance shatters!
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
