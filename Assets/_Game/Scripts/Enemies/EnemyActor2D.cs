using System;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Modular Chapter 1 enemy controller supporting 3 distinct non-recolored archetypes:
    /// - Guard: Front riot shield blocks light frontal strikes until shattered; Gold-parryable baton swing.
    /// - Dancer: Sweeping fan combo (Gold-parryable) + speed/attack cheer aura for nearby allies.
    /// - Delivery: Agile kiting thrower (meal-box projectiles) + Red-flash hyper-armor rush!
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

        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float Poise { get; private set; }
        public float MaxPoise { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsDazed => _dazeTimer > 0f;
        public bool IsPinned => _pinTimer > 0f;
        public bool ShieldIntact { get; private set; }
        public TelegraphType ActiveTelegraph { get; private set; } = TelegraphType.None;
        public bool InGoldParryWindow =>
            ActiveTelegraph == TelegraphType.GoldParry && _windupRemaining > 0f &&
            _windupRemaining <= CombatTuning.GoldParryWindow;
        public bool InRedDodgeWindow =>
            ActiveTelegraph == TelegraphType.RedUnblockable && _windupRemaining > 0f &&
            _windupRemaining <= 0.45f;

        public event Action<EnemyActor2D> OnEnteredDaze;
        public event Action<EnemyActor2D> OnDefeated;

        private EnemySpec _spec;
        private Rigidbody2D _rb;
        private float _dazeTimer;
        private float _pinTimer;
        private float _hurtStaggerTimer;
        private float _attackCooldown;
        private float _windupRemaining;
        private float _auraBuffTimer;
        private float _groundY;

        // World-space overhead mini status & telegraph indicator
        private Transform _hudRoot;
        private Transform _hpFill;
        private Transform _poiseFill;
        private SpriteRenderer _telegraphRing;
        private SpriteRenderer _dazeRing;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.freezeRotation = true;
            _rb.gravityScale = 3.2f;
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
            _attackCooldown = UnityEngine.Random.Range(0.45f, 1.15f);
            if (anim != null) anim.SetGroundReferenceY(_groundY);
            BuildOverheadBars();
        }

        private void BuildOverheadBars()
        {
            if (circleSprite == null) return;
            _hudRoot = new GameObject("OverheadStatus").transform;
            _hudRoot.SetParent(transform, false);
            _hudRoot.localPosition = new Vector3(0f, 2.58f, 0f);

            MakeBarPart("HpBg", Vector3.zero, new Vector2(1.12f, 0.12f), new Color(0.10f, 0.09f, 0.13f, 0.88f), SortingOrder.TelegraphBadges);
            _hpFill = MakeBarPart("HpFill", Vector3.zero, new Vector2(1.06f, 0.08f), new Color(0.92f, 0.24f, 0.24f, 0.96f), SortingOrder.TelegraphBadges + 1);

            MakeBarPart("PoiseBg", new Vector3(0f, -0.14f, 0f), new Vector2(1.12f, 0.08f), new Color(0.10f, 0.09f, 0.13f, 0.85f), SortingOrder.TelegraphBadges);
            _poiseFill = MakeBarPart("PoiseFill", new Vector3(0f, -0.14f, 0f), new Vector2(0.01f, 0.05f), new Color(1f, 0.80f, 0.24f, 0.98f), SortingOrder.TelegraphBadges + 1);

            if (ringSprite != null)
            {
                var tgGo = new GameObject("TelegraphFlash");
                tgGo.transform.SetParent(transform, false);
                tgGo.transform.localPosition = new Vector3(0f, 2.22f, 0f);
                _telegraphRing = tgGo.AddComponent<SpriteRenderer>();
                _telegraphRing.sprite = ringSprOrRing();
                _telegraphRing.sortingOrder = SortingOrder.TelegraphBadges + 2;
                _telegraphRing.enabled = false;

                var dzGo = new GameObject("DazeHalo");
                dzGo.transform.SetParent(transform, false);
                dzGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                _dazeRing = dzGo.AddComponent<SpriteRenderer>();
                _dazeRing.sprite = ringSprite;
                _dazeRing.sortingOrder = SortingOrder.TelegraphBadges - 1;
                _dazeRing.color = new Color(1f, 0.82f, 0.22f, 0.85f);
                _dazeRing.enabled = false;
            }
        }

        private Sprite ringSprOrRing() => ringSprite;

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
            if (IsDead) return;
            float dt = Time.deltaTime;
            _attackCooldown -= dt;
            _auraBuffTimer -= dt;

            if (_pinTimer > 0f) _pinTimer -= dt;
            if (_hurtStaggerTimer > 0f) _hurtStaggerTimer -= dt;

            if (_dazeTimer > 0f)
            {
                _dazeTimer -= dt;
                CancelWindup();
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                if (_dazeRing != null)
                {
                    _dazeRing.enabled = true;
                    float pulse = 0.85f + 0.14f * Mathf.Sin(Time.time * 10f);
                    _dazeRing.transform.localScale = new Vector3(pulse, pulse * 0.55f, 1f);
                }
                if (_dazeTimer <= 0f)
                {
                    Poise = 0f;
                    if (_dazeRing != null) _dazeRing.enabled = false;
                }
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, true, dt);
                return;
            }

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero == null)
            {
                anim?.TickLocomotion(0f, true, dt);
                return;
            }

            float dx = hero.transform.position.x - transform.position.x;
            float dist = Mathf.Abs(dx);
            int dirToHero = dx >= 0f ? 1 : -1;

            // Dancer cheer aura: speeds up nearby allies every few seconds
            if (enemyId == EnemyId.Dancer && _auraBuffTimer <= 0f)
            {
                _auraBuffTimer = 3.2f;
                foreach (var ally in ActiveEnemies)
                {
                    if (ally != null && !ally.IsDead && Vector2.Distance(ally.transform.position, transform.position) < 4.5f)
                        ally._attackCooldown = Mathf.Min(ally._attackCooldown, 0.35f);
                }
            }

            // Active windup telegraph tick
            if (ActiveTelegraph != TelegraphType.None)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _windupRemaining -= dt;
                UpdateTelegraphVisual();
                if (_windupRemaining <= 0f)
                    ExecuteAttack(hero, dirToHero);
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, true, dt);
                return;
            }

            if (_hurtStaggerTimer > 0f || IsPinned)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.85f, _rb.linearVelocity.y);
                UpdateOverheadBars();
                anim?.TickLocomotion(0f, true, dt);
                return;
            }

            anim?.SetFacing(dirToHero);

            // Movement & positioning
            float vx = 0f;
            if (dist > _spec.PreferredRange + 0.25f && dist < 13f)
            {
                vx = dirToHero * _spec.MoveSpeed;
            }
            else if (_spec.ThrowsProjectiles && dist < 2.3f)
            {
                // Delivery rider kites back slightly before throwing or charging
                vx = -dirToHero * (_spec.MoveSpeed * 0.72f);
            }

            _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);

            // Attempt attack if within range and holding an attack token (<= 2 simultaneous attackers)
            if (dist <= _spec.AttackRange && _attackCooldown <= 0f && CombatTokenPool.TryAcquire(this))
            {
                BeginWindup(dist);
            }

            UpdateOverheadBars();
            anim?.TickLocomotion(Mathf.Abs(vx) / Mathf.Max(0.1f, _spec.MoveSpeed), true, dt);
        }

        private void BeginWindup(float distToHero)
        {
            if (enemyId == EnemyId.Delivery && distToHero > 2.8f)
            {
                // Ranged meal-box toss uses Gold telegraph; close shoulder-rush uses Red unblockable!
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
            Color col = gold
                ? new Color(1f, 0.84f, 0.18f, 0.96f)
                : new Color(1f, 0.20f, 0.22f, 0.96f);
            _telegraphRing.color = col;

            float total = gold ? CombatTuning.YellowWindup : CombatTuning.RedWindup;
            float frac = Mathf.Clamp01(_windupRemaining / total);
            float sc = Mathf.Lerp(0.32f, 0.68f, frac);
            _telegraphRing.transform.localScale = Vector3.one * sc;
        }

        private void ExecuteAttack(HeroController2D hero, int dir)
        {
            TelegraphType firedType = ActiveTelegraph;
            CancelWindup();
            _attackCooldown = UnityEngine.Random.Range(1.65f, 2.35f);
            anim?.SetFacing(dir);
            anim?.PlayAttackPose(0.30f);

            if (enemyId == EnemyId.Delivery && Vector2.Distance(hero.transform.position, transform.position) > 2.4f && mealBoxSprite != null)
            {
                // Throw arcing thermal takeout box!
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

            // Melee / rush strike
            if (firedType == TelegraphType.RedUnblockable)
                _rb.linearVelocity = new Vector2(dir * 7.2f, _rb.linearVelocity.y);

            Color arcCol = firedType == TelegraphType.RedUnblockable
                ? new Color(1f, 0.24f, 0.22f, 0.9f)
                : new Color(1f, 0.82f, 0.25f, 0.85f);
            GameFeelDirector.Instance?.SpawnSlashArc(transform.position + new Vector3(dir * 0.85f, 1.0f, 0f), dir, arcCol, 1.25f);
            AudioDirector.Instance?.Play(SfxId.SwingHeavy);

            if (Mathf.Abs(hero.transform.position.x - transform.position.x) <= _spec.AttackRange + 0.35f &&
                Mathf.Abs(hero.transform.position.y - transform.position.y) <= 1.35f)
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

        /// <summary>
        /// Called when incoming hero triggers a Gold Parry Assist against this enemy's windup!
        /// </summary>
        public void OnParriedByHero(int heroDir)
        {
            CancelWindup();
            _attackCooldown = 2.0f;
            TakeHit(22f, MaxPoise * 0.65f, heroDir, breaksShield: true, pinBriefly: false);
        }

        public void TakeHit(float damage, float poiseDmg, int hitDir, bool breaksShield, bool pinBriefly = false)
        {
            if (IsDead) return;

            // Riot-Shield Guard frontal block logic
            bool hitFromFront = anim != null && hitDir == -anim.Facing;
            if (ShieldIntact && hitFromFront && !IsDazed)
            {
                if (breaksShield)
                {
                    ShieldIntact = false;
                    Poise += poiseDmg * 1.35f;
                    AudioDirector.Instance?.Play(SfxId.ShieldBreak);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(0.55f, 0.92f, 1f, 0.95f), 2.1f, 0.24f);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_shield_break"), new Color(0.45f, 0.95f, 1f));
                }
                else
                {
                    damage *= 0.22f;
                    poiseDmg *= 0.35f;
                    AudioDirector.Instance?.Play(SfxId.HitShield);
                    anim?.TriggerFlash(new Color(0.55f, 0.88f, 1f, 1f), 0.08f);
                }
            }

            if (IsDazed) damage *= 1.35f;

            Hp = Mathf.Max(0f, Hp - damage);
            Poise = Mathf.Min(MaxPoise, Poise + poiseDmg);

            if (pinBriefly) _pinTimer = Mathf.Max(_pinTimer, 1.15f);

            // Red hyper-armor windup resists light flinch unless guard-broken or dazed
            bool hyperArmor = ActiveTelegraph == TelegraphType.RedUnblockable && Poise < MaxPoise;
            if (!hyperArmor)
            {
                CancelWindup();
                _hurtStaggerTimer = 0.26f;
                _rb.linearVelocity = new Vector2(hitDir * 3.2f, 1.4f);
                anim?.PlayHurtPose(0.24f);
            }
            else
            {
                anim?.TriggerFlash(new Color(1f, 0.55f, 0.55f, 1f), 0.08f);
            }

            GameFeelDirector.Instance?.SpawnBloodBurst(transform.position + Vector3.up * 0.95f, hitDir, 8, _groundY + 0.04f);

            if (Hp <= 0f)
            {
                Die(hitDir);
                return;
            }

            if (!IsDazed && Poise >= MaxPoise)
            {
                _dazeTimer = CombatTuning.DazeDuration;
                CancelWindup();
                AudioDirector.Instance?.Play(SfxId.CheckpointBell, 0.12f);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(1f, 0.84f, 0.22f, 0.95f), 2.4f, 0.28f);
                OnEnteredDaze?.Invoke(this);
            }

            UpdateOverheadBars();
        }

        private void UpdateOverheadBars()
        {
            if (_hudRoot == null) return;
            float hpFrac = MaxHp > 0f ? Mathf.Clamp01(Hp / MaxHp) : 0f;
            float pFrac = MaxPoise > 0f ? Mathf.Clamp01(Poise / MaxPoise) : 0f;

            if (_hpFill != null)
            {
                _hpFill.localScale = new Vector3(1.06f * hpFrac, 0.08f, 1f);
                _hpFill.localPosition = new Vector3(-0.53f * (1f - hpFrac), 0f, 0f);
            }
            if (_poiseFill != null)
            {
                _poiseFill.localScale = new Vector3(Mathf.Max(0.01f, 1.06f * pFrac), 0.05f, 1f);
                _poiseFill.localPosition = new Vector3(-0.53f * (1f - pFrac), -0.14f, 0f);
            }
        }

        private void Die(int hitDir)
        {
            IsDead = true;
            CancelWindup();
            if (_hudRoot != null) _hudRoot.gameObject.SetActive(false);
            if (_dazeRing != null) _dazeRing.enabled = false;
            AudioDirector.Instance?.Play(SfxId.EnemyDown);
            GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopHeavy);
            GameFeelDirector.Instance?.SpawnBloodBurst(transform.position + Vector3.up * 0.9f, hitDir, 11, _groundY + 0.04f);
            OnDefeated?.Invoke(this);
            Destroy(gameObject, 0.12f);
        }
    }

    /// <summary>
    /// Shared crisp 1x1 white sprite helper for world-space micro bars.
    /// </summary>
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
