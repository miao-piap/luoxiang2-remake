using System;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// V10 Arcade VFX & Game-Feel Director:
    /// - Trauma-squared sine camera shake (game-feel Pattern 1) — zero harsh random buzzing!
    /// - Realtime-deadline hit-stop (game-feel Pattern 2) — survives overlapping hits cleanly!
    /// - Built-in 2D Additive shader material + Kenney CC0 & 2x-supersampled comic ink VFX sprites.
    /// - Pooled ParticleSystem emitters & pooled transient SpriteRenderers (zero per-hit Instantiate/Destroy churn).
    /// </summary>
    public sealed class GameFeelDirector : MonoBehaviour
    {
        public static GameFeelDirector Instance { get; private set; }

        [Header("Legacy / Fallback Sprites")]
        public Sprite circleSprite;
        public Sprite ringSprite;
        public Sprite slashSprite;

        [Header("V10 Additive Shader Material")]
        public Material additiveVfxMaterial;

        [Header("V31 Custom Shaders & Multi-Frame Flipbooks")]
        public Material energyScrollVfxMaterial;
        public Material afterimageVfxMaterial;
        public Sprite blinkBeamSprite;
        public Sprite crossSlashSprite;
        public Sprite windRibbonSprite;
        public Sprite rockChunkSprite;
        public Sprite shieldShardSprite;
        public Sprite hitRingSharpSprite;
        public Sprite[] impactFlipbookGold;
        public Sprite[] impactFlipbookCrimson;

        public int ActiveFxCount => _activeFx.Count;
        public int PooledFxCount => _fxPool.Count;

        [Header("V10 Kenney CC0 & Comic VFX Sprites")]
        public Sprite softGlowSprite;
        public Sprite sparkStreakSprite;
        public Sprite impactStarSprite;
        public Sprite shockWaveSprite;
        public Sprite smokePuffSprite;
        public Sprite flameWispSprite;
        public Sprite muzzleFlashSprite;
        public Sprite electricArcSprite;
        public Sprite scorchCrackSprite;
        public Sprite bloodSplatSprite;
        public Sprite slashLightSprite;
        public Sprite slashHeavySprite;
        public Sprite slashSpinSprite;
        public Sprite impactBurstSprite;
        public Sprite dustRingSprite;
        public Sprite bossRuneCircleSprite;
        public Sprite luoSkillQuakeSprite;
        public Sprite xiaWindVortexSprite;

        [Header("V32 Complete Remaining VFX Sprites")]
        public Sprite fistShockConeSprite;
        public Sprite fistWhirlwindSprite;
        public Sprite shurikenAuraSprite;
        public Sprite healAuraSprite;

        [Header("Ailisi Flipbook Sequences (multi-frame VFX)")]
        public Sprite[] slashLightSeq;
        public Sprite[] slashHeavySeq;
        public Sprite[] slashSpinSeq;
        public Sprite[] fistShockConeSeq;
        public Sprite[] fistWhirlwindSeq;
        public Sprite[] impactBurstSeq;
        public Sprite[] dustRingSeq;
        public Sprite[] shockWaveSeq;
        public Sprite[] healAuraSeq;
        public Sprite[] luoSkillQuakeSeq;
        public Sprite[] xiaWindVortexSeq;
        public Sprite[] bossRuneCircleSeq;
        public Sprite[] crossSlashSeq;
        public Sprite[] blinkBeamSeq;

        public bool IsPaused { get; private set; }
        public bool IsTutorialModalPaused { get; private set; }
        public float ShakeOffsetX { get; private set; }
        public float ShakeOffsetY { get; private set; }

        private double _hitstopUntilRealtime;
        private float _bulletTimeRemaining;
        private float _guidedSlowMoRemaining;
        private float _trauma;
        private float _shakeClock;

        private readonly Queue<GameObject> _puddleQueue = new Queue<GameObject>();
        private readonly Queue<GameObject> _craterQueue = new Queue<GameObject>();
        private readonly Queue<SpriteRenderer> _fxPool = new Queue<SpriteRenderer>();
        private readonly List<TransientFx> _activeFx = new List<TransientFx>();

        private Material _defaultSpriteMat;
        private Material _cachedAdditiveBase;
        private Transform _fxPoolRoot;

        // Pooled 2D ParticleSystem emitters (zero plain dots!)
        private ParticleSystem _hitSparkPs;
        private ParticleSystem _dustPuffPs;
        private ParticleSystem _pickupBurstPs;
        private ParticleSystem _emberSteamPs;
        private ParticleSystem _electricSparkPs;
        private ParticleSystem _woodDebrisPs;
        private ParticleSystem _rockDebrisPs;
        private ParticleSystem _shieldShardPs;
        private ParticleSystem _windSwirlPs;

        private struct TransientFx
        {
            public Transform tf;
            public SpriteRenderer sr;
            public Vector2 velocity;
            public float gravity;
            public float groundY;
            public bool spawnPuddle;
            public float elapsed;
            public float duration;
            public Vector3 startScale;
            public Vector3 endScale;
            public float startRotZ;
            public float endRotZ;
            public Color baseColor;
            public bool easeOutQuad;
            public Sprite[] flipbookFrames;
            public float[] flipbookWeights;
            public float alphaHoldUntil;
            public bool resetFlipX;
        }

        private void Awake()
        {
            Instance = this;
            _fxPoolRoot = new GameObject("PooledTransientVfx").transform;
            _fxPoolRoot.SetParent(transform, false);

            Shader defSh = Shader.Find("Sprites/Default");
            if (defSh != null) _defaultSpriteMat = new Material(defSh);
            _cachedAdditiveBase = additiveVfxMaterial != null ? additiveVfxMaterial : _defaultSpriteMat;

            InitializePooledParticles();
        }

        private void OnDisable()
        {
            _hitstopUntilRealtime = 0;
            _bulletTimeRemaining = 0f;
            _guidedSlowMoRemaining = 0f;
            _trauma = 0f;
            ShakeOffsetX = ShakeOffsetY = 0f;
            IsTutorialModalPaused = false;
            if (!IsPaused) Time.timeScale = 1f;
        }

        private Material BuildParticleMaterial(Sprite spr, bool additive)
        {
            Material mat;
            if (additive && additiveVfxMaterial != null)
            {
                mat = new Material(additiveVfxMaterial);
            }
            else
            {
                Shader sh = Shader.Find("Sprites/Default");
                mat = sh != null ? new Material(sh) : null;
            }
            if (mat != null && spr != null)
                mat.mainTexture = spr.texture;
            return mat;
        }

        private ParticleSystem CreatePooledEmitter(string psName, Sprite spr, bool additive, int order,
            float startSizeMin, float startSizeMax, float lifeMin, float lifeMax,
            float speedMin, float speedMax, float gravityMod, int maxParticles,
            bool stretched = false, float stretchVelScale = 0.055f, float stretchLenScale = 2.0f,
            bool randomRotation = false, bool spinOverLife = false, float endAlpha = 0f)
        {
            var go = new GameObject(psName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(startSizeMin, startSizeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.gravityModifier = gravityMod;
            main.maxParticles = maxParticles;
            if (randomRotation)
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.14f;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.85f), new Keyframe(0.18f, 1.0f), new Keyframe(1f, 0.0f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(endAlpha, 1f) });
            colLife.color = grad;

            if (spinOverLife)
            {
                var rotLife = ps.rotationOverLifetime;
                rotLife.enabled = true;
                rotLife.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            }

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (stretched)
            {
                rend.renderMode = ParticleSystemRenderMode.Stretch;
                rend.velocityScale = stretchVelScale;
                rend.lengthScale = stretchLenScale;
            }
            else
            {
                rend.renderMode = ParticleSystemRenderMode.Billboard;
            }
            var mat = BuildParticleMaterial(spr != null ? spr : circleSprite, additive);
            if (mat != null) rend.material = mat;
            rend.sortingOrder = order;
            return ps;
        }

        private void InitializePooledParticles()
        {
            _hitSparkPs = CreatePooledEmitter("Ps_HitSparks", sparkStreakSprite, additive: true,
                SortingOrder.CombatVfx + 3, 0.10f, 0.20f, 0.14f, 0.26f, 5.5f, 10.5f, 0.65f, 180,
                stretched: true, stretchVelScale: 0.055f, stretchLenScale: 2.0f);

            _dustPuffPs = CreatePooledEmitter("Ps_DustPuffs", smokePuffSprite, additive: false,
                SortingOrder.GroundDecals + 4, 0.35f, 0.68f, 0.32f, 0.56f, 0.8f, 2.4f, -0.18f, 90,
                randomRotation: true, spinOverLife: true);

            _pickupBurstPs = CreatePooledEmitter("Ps_PickupBurst", impactStarSprite, additive: true,
                SortingOrder.CombatVfx + 4, 0.16f, 0.32f, 0.34f, 0.62f, 1.4f, 3.8f, -0.12f, 90,
                randomRotation: true, spinOverLife: true);

            _emberSteamPs = CreatePooledEmitter("Ps_EmberSteam", flameWispSprite, additive: true,
                SortingOrder.CombatVfx + 1, 0.34f, 0.64f, 0.28f, 0.54f, 0.8f, 2.6f, -0.55f, 120,
                randomRotation: true, spinOverLife: true);

            _electricSparkPs = CreatePooledEmitter("Ps_ElectricArcs", electricArcSprite, additive: true,
                SortingOrder.CombatVfx + 4, 0.32f, 0.62f, 0.10f, 0.20f, 0.6f, 2.2f, 0f, 90,
                randomRotation: true);

            _woodDebrisPs = CreatePooledEmitter("Ps_WoodDebris", bloodSplatSprite, additive: false,
                SortingOrder.CombatVfx + 1, 0.22f, 0.42f, 0.35f, 0.60f, 2.6f, 5.8f, 2.2f, 80,
                randomRotation: true, spinOverLife: true);

            _rockDebrisPs = CreatePooledEmitter("Ps_RockDebris", rockChunkSprite != null ? rockChunkSprite : bloodSplatSprite, additive: false,
                SortingOrder.CombatVfx + 2, 0.24f, 0.46f, 0.42f, 0.72f, 3.0f, 6.8f, 2.8f, 96,
                randomRotation: true, spinOverLife: true);

            _shieldShardPs = CreatePooledEmitter("Ps_ShieldShards", shieldShardSprite != null ? shieldShardSprite : impactStarSprite, additive: false,
                SortingOrder.CombatVfx + 3, 0.24f, 0.48f, 0.40f, 0.70f, 3.4f, 7.6f, 2.2f, 96,
                randomRotation: true, spinOverLife: true);

            _windSwirlPs = CreatePooledEmitter("Ps_WindSwirl", windRibbonSprite != null ? windRibbonSprite : smokePuffSprite, additive: true,
                SortingOrder.CombatVfx + 2, 0.40f, 0.85f, 0.36f, 0.62f, 1.0f, 2.6f, -0.75f, 72,
                randomRotation: true, spinOverLife: true);
        }

        public void EmitRockDebris(Vector3 pos, int count = 14)
        {
            if (_rockDebrisPs == null) return;
            int n = Mathf.Clamp(count, 4, 24);
            for (int i = 0; i < n; i++)
            {
                float vx = UnityEngine.Random.Range(-5.6f, 5.6f);
                float vy = UnityEngine.Random.Range(4.2f, 8.8f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.9f, 0.9f), UnityEngine.Random.Range(0.05f, 0.25f), 0f),
                    velocity = new Vector3(vx, vy, 0f),
                    startColor = Color.white,
                    startSize = UnityEngine.Random.Range(0.24f, 0.48f),
                    startLifetime = UnityEngine.Random.Range(0.45f, 0.74f)
                };
                _rockDebrisPs.Emit(ep, 1);
            }
        }

        public void EmitShieldShards(Vector3 pos, int count = 16)
        {
            if (_shieldShardPs == null) return;
            int n = Mathf.Clamp(count, 6, 28);
            for (int i = 0; i < n; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(3.2f, 8.2f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), UnityEngine.Random.Range(-0.28f, 0.28f), 0f),
                    velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 2.8f, 0f),
                    startColor = new Color(0.92f, 0.98f, 1f, 0.95f),
                    startSize = UnityEngine.Random.Range(0.22f, 0.48f),
                    startLifetime = UnityEngine.Random.Range(0.40f, 0.72f)
                };
                _shieldShardPs.Emit(ep, 1);
            }
        }

        public void EmitWindSwirl(Vector3 pos, int count = 12)
        {
            if (_windSwirlPs == null) return;
            int n = Mathf.Clamp(count, 4, 20);
            for (int i = 0; i < n; i++)
            {
                float ang = (i / (float)n) * Mathf.PI * 2f;
                float r = UnityEngine.Random.Range(0.35f, 1.45f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(Mathf.Cos(ang) * r, UnityEngine.Random.Range(0.05f, 0.65f), 0f),
                    velocity = new Vector3(-Mathf.Sin(ang) * 2.2f, UnityEngine.Random.Range(1.8f, 4.0f), 0f),
                    startColor = new Color(0.44f, 1.0f, 0.86f, 0.82f),
                    startSize = UnityEngine.Random.Range(0.38f, 0.82f),
                    startLifetime = UnityEngine.Random.Range(0.38f, 0.62f)
                };
                _windSwirlPs.Emit(ep, 1);
            }
        }

        public void EmitHitSparks(Vector3 pos, Color color, int count = 10)
        {
            EmitDirectionalSparks(pos, 1, color, count);
        }

        public void EmitDirectionalSparks(Vector3 pos, int hitDir, Color color, int count = 10)
        {
            if (_hitSparkPs == null) return;
            int n = Mathf.Clamp(count, 4, 24);
            int dir = hitDir >= 0 ? 1 : -1;
            for (int i = 0; i < n; i++)
            {
                float ang = UnityEngine.Random.Range(-55f, 55f) * Mathf.Deg2Rad;
                if (UnityEngine.Random.value < 0.22f)
                    ang = UnityEngine.Random.Range(125f, 235f) * Mathf.Deg2Rad; // slight back-spray
                float spd = UnityEngine.Random.Range(5.2f, 11.5f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.10f, 0.10f), UnityEngine.Random.Range(-0.12f, 0.12f), 0f),
                    velocity = new Vector3(Mathf.Cos(ang) * spd * dir, Mathf.Sin(ang) * spd + 1.2f, 0f),
                    startColor = color,
                    startSize = UnityEngine.Random.Range(0.08f, 0.15f),
                    startLifetime = UnityEngine.Random.Range(0.11f, 0.22f)
                };
                _hitSparkPs.Emit(ep, 1);
            }
        }

        public void EmitDustPuff(Vector3 pos, int count = 5, Color? tint = null)
        {
            if (_dustPuffPs == null) return;
            Color col = tint ?? new Color(0.80f, 0.70f, 0.56f, 0.52f);
            int n = Mathf.Clamp(count, 2, 14);
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0.02f, 0.16f), 0f),
                    velocity = new Vector3(UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(0.45f, 1.6f), 0f),
                    startColor = col,
                    startSize = UnityEngine.Random.Range(0.38f, 0.76f)
                };
                _dustPuffPs.Emit(ep, 1);
            }
        }

        public void EmitPickupBurst(Vector3 pos, Color color, int count = 12)
        {
            if (_pickupBurstPs == null) return;
            int n = Mathf.Clamp(count, 1, 20);
            for (int i = 0; i < n; i++)
            {
                float spd = n == 1 ? UnityEngine.Random.Range(0.5f, 1.1f) : UnityEngine.Random.Range(1.6f, 4.0f);
                float ang = n == 1 ? UnityEngine.Random.Range(60f, 120f) * Mathf.Deg2Rad : UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), UnityEngine.Random.Range(-0.18f, 0.22f), 0f),
                    velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f),
                    startColor = color,
                    startSize = n == 1 ? UnityEngine.Random.Range(0.18f, 0.28f) : UnityEngine.Random.Range(0.16f, 0.32f)
                };
                _pickupBurstPs.Emit(ep, 1);
            }
        }

        public void EmitFlameEmbers(Vector3 pos, Color color, int count = 4)
        {
            if (_emberSteamPs == null) return;
            int n = Mathf.Clamp(count, 1, 16);
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.34f, 0.34f), UnityEngine.Random.Range(-0.28f, 0.42f), 0f),
                    velocity = new Vector3(UnityEngine.Random.Range(-0.9f, 0.9f), UnityEngine.Random.Range(1.2f, 3.0f), 0f),
                    startColor = color,
                    startSize = UnityEngine.Random.Range(0.32f, 0.62f),
                    startLifetime = UnityEngine.Random.Range(0.26f, 0.50f)
                };
                _emberSteamPs.Emit(ep, 1);
            }
        }

        public void EmitElectricBurst(Vector3 pos, Color color, int count = 8)
        {
            if (_electricSparkPs == null) return;
            int n = Mathf.Clamp(count, 2, 22);
            for (int i = 0; i < n; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(0.8f, 2.8f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(-0.25f, 0.25f), 0f),
                    velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f),
                    startColor = color,
                    startSize = UnityEngine.Random.Range(0.38f, 0.72f),
                    startLifetime = UnityEngine.Random.Range(0.09f, 0.19f)
                };
                _electricSparkPs.Emit(ep, 1);
            }
        }

        public void EmitCrateSmash(Vector3 pos)
        {
            if (_woodDebrisPs != null)
            {
                Color wood = new Color(0.66f, 0.44f, 0.22f, 0.92f);
                for (int i = 0; i < 6; i++)
                {
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = pos + new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(-0.15f, 0.25f), 0f),
                        velocity = new Vector3(UnityEngine.Random.Range(-3.8f, 3.8f), UnityEngine.Random.Range(2.4f, 6.2f), 0f),
                        startColor = wood,
                        startSize = UnityEngine.Random.Range(0.28f, 0.48f)
                    };
                    _woodDebrisPs.Emit(ep, 1);
                }
            }
            EmitDustPuff(pos, 7, new Color(0.84f, 0.72f, 0.52f, 0.62f));
        }

        public void SetMenuPause(bool paused)
        {
            IsPaused = paused;
            ApplyTimeScale();
        }

        public void SetTutorialPause(bool paused)
        {
            IsTutorialModalPaused = paused;
            ApplyTimeScale();
        }

        public void TriggerHitstop(float seconds)
        {
            if (seconds <= 0f) return;
            _hitstopUntilRealtime = Math.Max(_hitstopUntilRealtime, Time.realtimeSinceStartupAsDouble + seconds);
            ApplyTimeScale();
        }

        public void TriggerBulletTime(float seconds)
        {
            _bulletTimeRemaining = Mathf.Max(_bulletTimeRemaining, seconds);
            ApplyTimeScale();
        }

        public void TriggerGuidedTutorialSlowMo(float seconds)
        {
            _guidedSlowMoRemaining = Mathf.Max(_guidedSlowMoRemaining, seconds);
            ApplyTimeScale();
        }

        public void ClearGuidedTutorialSlowMo()
        {
            _guidedSlowMoRemaining = 0f;
            ApplyTimeScale();
        }

        public void TriggerShake(float amplitude, float duration)
        {
            // Map legacy amplitude into decaying trauma [0..1]
            float add = Mathf.Clamp(amplitude * 2.2f, 0.12f, 0.85f);
            _trauma = Mathf.Clamp01(_trauma + add);
        }

        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + Mathf.Max(0f, amount));
        }

        private void ApplyTimeScale()
        {
            if (IsPaused || IsTutorialModalPaused)
            {
                Time.timeScale = 0f;
                return;
            }
            if (_hitstopUntilRealtime > Time.realtimeSinceStartupAsDouble)
            {
                Time.timeScale = 0.03f;
                return;
            }
            if (_guidedSlowMoRemaining > 0f)
            {
                Time.timeScale = 0.18f;
                return;
            }
            if (_bulletTimeRemaining > 0f)
            {
                Time.timeScale = CombatTuning.RedBulletTimeScale;
                return;
            }
            Time.timeScale = 1f;
        }

        private void Update()
        {
            float unscaled = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (!IsPaused && !IsTutorialModalPaused)
            {
                bool changed = false;
                if (_hitstopUntilRealtime > 0 && Time.realtimeSinceStartupAsDouble >= _hitstopUntilRealtime)
                {
                    _hitstopUntilRealtime = 0;
                    changed = true;
                }
                else if (_hitstopUntilRealtime <= 0 && _guidedSlowMoRemaining > 0f)
                {
                    _guidedSlowMoRemaining -= unscaled;
                    if (_guidedSlowMoRemaining <= 0f) changed = true;
                }
                else if (_hitstopUntilRealtime <= 0 && _bulletTimeRemaining > 0f)
                {
                    _bulletTimeRemaining -= unscaled;
                    if (_bulletTimeRemaining <= 0f) changed = true;
                }
                if (changed) ApplyTimeScale();

                if (_trauma > 0f)
                {
                    _trauma = Mathf.Max(0f, _trauma - 2.4f * unscaled);
                    _shakeClock += unscaled;
                    float shake = _trauma * _trauma * 0.42f;
                    ShakeOffsetX = (0.6f * Mathf.Sin(_shakeClock * 22.0f) + 0.4f * Mathf.Sin(_shakeClock * 37.0f + 1.3f)) * shake;
                    ShakeOffsetY = (0.6f * Mathf.Sin(_shakeClock * 25.0f + 0.7f) + 0.4f * Mathf.Sin(_shakeClock * 41.0f + 2.1f)) * shake * 0.75f;
                }
                else
                {
                    ShakeOffsetX = ShakeOffsetY = 0f;
                }
            }

            TickTransientFx(Time.deltaTime);
        }

        private SpriteRenderer RentFxRenderer(string objName, Sprite spr, bool additive, int order, Material matOverride = null)
        {
            SpriteRenderer sr = null;
            while (_fxPool.Count > 0 && sr == null)
                sr = _fxPool.Dequeue();

            if (sr == null)
            {
                var go = new GameObject(objName);
                go.transform.SetParent(_fxPoolRoot, true);
                sr = go.AddComponent<SpriteRenderer>();
            }
            else
            {
                sr.gameObject.name = objName;
                sr.gameObject.SetActive(true);
            }

            sr.sprite = spr;
            sr.flipX = false;
            sr.flipY = false;
            sr.transform.rotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one;
            sr.sortingOrder = order;
            sr.sharedMaterial = matOverride != null
                ? matOverride
                : (additive && _cachedAdditiveBase != null ? _cachedAdditiveBase : _defaultSpriteMat);
            return sr;
        }

        private void ReturnFxRenderer(SpriteRenderer sr)
        {
            if (sr == null) return;
            sr.gameObject.SetActive(false);
            sr.sprite = null;
            sr.flipX = false;
            sr.flipY = false;
            sr.sharedMaterial = _defaultSpriteMat;
            if (_fxPool.Count < 64)
                _fxPool.Enqueue(sr);
            else
                Destroy(sr.gameObject);
        }

        public void SpawnAfterimage(SpriteRenderer sourceSr, Color tint, float duration = 0.24f)
        {
            if (sourceSr == null || sourceSr.sprite == null) return;
            SpawnAfterimageAt(sourceSr, sourceSr.transform.position, tint, duration);
        }

        public void SpawnAfterimageAt(SpriteRenderer sourceSr, Vector3 worldPos, Color tint, float duration = 0.24f)
        {
            if (sourceSr == null || sourceSr.sprite == null) return;
            var mat = afterimageVfxMaterial != null ? afterimageVfxMaterial : _defaultSpriteMat;
            var sr = RentFxRenderer("Fx_Afterimage", sourceSr.sprite, additive: false,
                Mathf.Max(SortingOrder.Shadows + 1, sourceSr.sortingOrder - 1), matOverride: mat);
            sr.transform.position = worldPos;
            sr.transform.rotation = sourceSr.transform.rotation;
            sr.transform.localScale = sourceSr.transform.lossyScale;
            sr.flipX = sourceSr.flipX;
            sr.flipY = sourceSr.flipY;
            sr.color = tint;

            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = Mathf.Max(0.08f, duration),
                startScale = sr.transform.localScale,
                endScale = sr.transform.localScale * 1.03f,
                baseColor = tint,
                easeOutQuad = true,
                resetFlipX = true
            });
        }

        public void SpawnSlashArc(Vector3 pos, int facing, Color color, float scale = 1.45f, float tiltDeg = 0f, bool isHeavy = false, bool isSpin = false)
        {
            Sprite spr = isSpin
                ? (slashSpinSprite != null ? slashSpinSprite : slashSprite)
                : isHeavy
                    ? (slashHeavySprite != null ? slashHeavySprite : slashSprite)
                    : (slashLightSprite != null ? slashLightSprite : slashSprite);
            Sprite[] slashSeq = isSpin ? slashSpinSeq : (isHeavy ? slashHeavySeq : slashLightSeq);
            if (spr == null) return;

            int dir = facing >= 0 ? 1 : -1;
            // V32 Luminous energy blade arc rendered through additive scroll shader for crisp tintable glow
            // Hand-painted light slash uses plain additive so the scroll shader
            // does not band or blow out its brush texture.
            var slashMat = (!isHeavy && !isSpin)
                ? _cachedAdditiveBase
                : (energyScrollVfxMaterial != null ? energyScrollVfxMaterial : _cachedAdditiveBase);
            var sr = RentFxRenderer("Fx_Slash", spr, additive: true, SortingOrder.CombatVfx + 1, matOverride: slashMat);
            sr.transform.position = pos;
            float baseAng = tiltDeg * dir;
            float sweep = (!isHeavy && !isSpin) ? 8f : 18f;
            float startAng = baseAng + sweep * dir;
            float endAng = baseAng - sweep * dir;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, startAng);

            // Hand-painted light slash already carries its white-hot/cyan palette;
            // multiplying it by a caller tint would muddy the brushwork.
            if (!isHeavy && !isSpin)
                color = new Color(1f, 1f, 1f, color.a);
            color.a = Mathf.Clamp01(color.a * 0.96f);
            sr.color = color;

            float baseSc = isSpin ? scale * 0.44f : (isHeavy ? scale * 0.48f : scale * 0.44f);
            bool handPaintedLight = !isHeavy && !isSpin;
            Vector3 s0 = new Vector3(dir * baseSc * (handPaintedLight ? 0.92f : 0.72f), baseSc * (handPaintedLight ? 0.92f : 0.72f), 1f);
            Vector3 s1 = new Vector3(dir * baseSc * (handPaintedLight ? 1.06f : 1.24f), baseSc * (handPaintedLight ? 1.02f : 1.16f), 1f);
            sr.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = isSpin ? 0.24f : (handPaintedLight ? 0.14f : 0.18f),
                startScale = s0,
                endScale = s1,
                startRotZ = startAng,
                endRotZ = endAng,
                baseColor = color,
                easeOutQuad = true,
                flipbookFrames = slashSeq,
                flipbookWeights = handPaintedLight ? new[] { 0.18f, 0.34f, 0.30f, 0.18f } : null,
                alphaHoldUntil = handPaintedLight ? 0.68f : 0f
            });
            EmitDirectionalSparks(pos + new Vector3(dir * 0.25f, 0f, 0f), dir, color, isHeavy ? 6 : 3);
        }

        public void SpawnFistPunchImpact(Vector3 pos, int facing, Color color, bool isWhirlwind = false, bool isHeavy = false)
        {
            int dir = facing >= 0 ? 1 : -1;
            var mat = energyScrollVfxMaterial != null ? energyScrollVfxMaterial : _cachedAdditiveBase;
            if (isWhirlwind)
            {
                Sprite wSpr = fistWhirlwindSprite != null ? fistWhirlwindSprite : slashSpinSprite;
                if (wSpr != null)
                {
                    var sr = RentFxRenderer("Fx_FistWhirlwind", wSpr, additive: true, SortingOrder.CombatVfx + 2, matOverride: mat);
                    sr.transform.position = pos;
                    sr.color = color;
                    Vector3 s0 = Vector3.one * 0.44f;
                    Vector3 s1 = Vector3.one * 0.50f;
                    sr.transform.localScale = s0;
                    _activeFx.Add(new TransientFx
                    {
                        tf = sr.transform,
                        sr = sr,
                        duration = 0.34f,
                        startScale = s0,
                        endScale = s1,
                        startRotZ = 0f,
                        endRotZ = 300f * dir,
                        baseColor = color,
                        easeOutQuad = true,
                        flipbookFrames = fistWhirlwindSeq
                    });
                }
                if (hitRingSharpSprite != null)
                {
                    var rs = RentFxRenderer("Fx_FistWhirlRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 1);
                    rs.transform.position = pos;
                    Color rc = new Color(color.r, color.g, color.b, 0.50f);
                    rs.color = rc;
                    rs.transform.localScale = Vector3.one * 0.25f;
                    _activeFx.Add(new TransientFx
                    {
                        tf = rs.transform,
                        sr = rs,
                        duration = 0.24f,
                        startScale = Vector3.one * 0.25f,
                        endScale = Vector3.one * 0.60f,
                        baseColor = rc,
                        easeOutQuad = true
                    });
                }
                SpawnHitImpact(pos, dir, color, isHeavy: true, isCrit: false);
                return;
            }

            Sprite cSpr = fistShockConeSprite != null ? fistShockConeSprite : slashLightSprite;
            if (cSpr != null)
            {
                var sr = RentFxRenderer("Fx_FistShockCone", cSpr, additive: true, SortingOrder.CombatVfx + 2, matOverride: mat);
                sr.transform.position = pos + new Vector3(dir * 0.22f, 0f, 0f);
                float tilt = UnityEngine.Random.Range(-8f, 8f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, tilt);
                sr.color = color;
                float sc = isHeavy ? 0.56f : 0.44f;
                Vector3 s0 = new Vector3(dir * sc * 0.62f, sc * 0.68f, 1f);
                Vector3 s1 = new Vector3(dir * sc * 1.32f, sc * 1.08f, 1f);
                sr.transform.localScale = s0;
                _activeFx.Add(new TransientFx
                {
                    tf = sr.transform,
                    sr = sr,
                    duration = isHeavy ? 0.24f : 0.20f,
                    startScale = s0,
                    endScale = s1,
                    startRotZ = tilt,
                    endRotZ = tilt,
                    baseColor = color,
                    easeOutQuad = true,
                    flipbookFrames = fistShockConeSeq
                });
            }
            if (hitRingSharpSprite != null)
            {
                var rs = RentFxRenderer("Fx_FistRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 3);
                rs.transform.position = pos + new Vector3(dir * 0.36f, 0f, 0f);
                Color rc = new Color(1f, 0.90f, 0.45f, 0.86f);
                rs.color = rc;
                rs.transform.localScale = Vector3.one * 0.12f;
                _activeFx.Add(new TransientFx
                {
                    tf = rs.transform,
                    sr = rs,
                    duration = 0.16f,
                    startScale = Vector3.one * 0.12f,
                    endScale = Vector3.one * (isHeavy ? 0.56f : 0.40f),
                    baseColor = rc,
                    easeOutQuad = true
                });
            }
            EmitDirectionalSparks(pos + new Vector3(dir * 0.28f, 0f, 0f), dir, color, isHeavy ? 10 : 6);
        }

        public void SpawnHealBurst(Vector3 groundPos)
        {
            if (healAuraSprite != null)
            {
                var mat = energyScrollVfxMaterial != null ? energyScrollVfxMaterial : _cachedAdditiveBase;
                var sr = RentFxRenderer("Fx_HealAura", healAuraSprite, additive: true, SortingOrder.CombatVfx + 2, matOverride: mat);
                sr.transform.position = groundPos + Vector3.up * 1.15f;
                Color hc = new Color(0.55f, 1.0f, 0.72f, 0.96f);
                sr.color = hc;
                Vector3 s0 = new Vector3(0.92f, 0.35f, 1f);
                Vector3 s1 = new Vector3(1.12f, 1.32f, 1f);
                sr.transform.localScale = s0;
                _activeFx.Add(new TransientFx
                {
                    tf = sr.transform,
                    sr = sr,
                    duration = 0.70f,
                    startScale = s0,
                    endScale = s1,
                    baseColor = hc,
                    easeOutQuad = true,
                    flipbookFrames = healAuraSeq
                });
            }
            SpawnShockwaveRing(groundPos + Vector3.up * 0.14f, new Color(0.32f, 0.98f, 0.56f, 0.92f), 2.4f, 0.34f, flatGround: true);
            EmitPickupBurst(groundPos + Vector3.up * 0.9f, new Color(0.52f, 1.0f, 0.72f, 1f), 14);
        }

        public void SpawnSwapFlash(Vector3 pos, Color heroColor, SpriteRenderer outgoingSr)
        {
            if (outgoingSr != null)
                SpawnAfterimageAt(outgoingSr, pos, new Color(heroColor.r, heroColor.g, heroColor.b, 0.78f), 0.24f);
            if (hitRingSharpSprite != null)
            {
                var sr = RentFxRenderer("Fx_SwapRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 3);
                sr.transform.position = pos + Vector3.up * 0.9f;
                Color rc = new Color(heroColor.r, heroColor.g, heroColor.b, 0.90f);
                sr.color = rc;
                sr.transform.localScale = Vector3.one * 0.18f;
                _activeFx.Add(new TransientFx
                {
                    tf = sr.transform,
                    sr = sr,
                    duration = 0.22f,
                    startScale = Vector3.one * 0.18f,
                    endScale = Vector3.one * 0.85f,
                    baseColor = rc,
                    easeOutQuad = true
                });
            }
            EmitPickupBurst(pos + Vector3.up * 0.95f, heroColor, 10);
        }

        public void SpawnHitImpact(Vector3 pos, int hitDir, Color color, bool isHeavy = false, bool isCrit = false)
        {
            bool isCrimson = color.r > 0.75f && color.g < 0.45f;
            bool hasHandPaintedBurst = impactBurstSeq != null && impactBurstSeq.Length > 0;
            Sprite[] fb = hasHandPaintedBurst ? null : isCrimson
                ? (impactFlipbookCrimson != null && impactFlipbookCrimson.Length > 0 ? impactFlipbookCrimson : impactFlipbookGold)
                : ((isHeavy || isCrit) && impactFlipbookGold != null && impactFlipbookGold.Length > 0 ? impactFlipbookGold : null);

            if (fb != null && fb.Length > 0 && fb[0] != null)
            {
                var fbSr = RentFxRenderer("Fx_ImpactFlipbook", fb[0], additive: true, SortingOrder.CombatVfx + 3);
                fbSr.transform.position = pos;
                float rot = UnityEngine.Random.Range(0f, 360f);
                fbSr.transform.rotation = Quaternion.Euler(0f, 0f, rot);
                Color fbCol = isCrimson ? new Color(1f, 0.36f, 0.48f, 1f) : Color.white;
                fbSr.color = fbCol;
                float fs = isCrit ? 0.92f : (isHeavy ? 0.76f : 0.62f);
                Vector3 fs0 = Vector3.one * (fs * 0.75f);
                Vector3 fs1 = Vector3.one * (fs * 1.25f);
                fbSr.transform.localScale = fs0;

                _activeFx.Add(new TransientFx
                {
                    tf = fbSr.transform,
                    sr = fbSr,
                    duration = isCrit ? 0.22f : 0.18f,
                    startScale = fs0,
                    endScale = fs1,
                    startRotZ = rot,
                    endRotZ = rot + 18f,
                    baseColor = fbCol,
                    easeOutQuad = true,
                    flipbookFrames = fb
                });
            }

            if (!hasHandPaintedBurst && hitRingSharpSprite != null && (isHeavy || isCrit))
            {
                var rsSr = RentFxRenderer("Fx_HitRingSharp", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 2);
                rsSr.transform.position = pos;
                rsSr.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                Color rc = isCrit ? new Color(1f, 0.88f, 0.38f, 0.90f) : new Color(color.r, color.g, color.b, 0.82f);
                rsSr.color = rc;
                Vector3 r0 = Vector3.one * 0.12f;
                Vector3 r1 = Vector3.one * (isCrit ? 0.56f : 0.44f);
                rsSr.transform.localScale = r0;
                _activeFx.Add(new TransientFx
                {
                    tf = rsSr.transform,
                    sr = rsSr,
                    duration = 0.16f,
                    startScale = r0,
                    endScale = r1,
                    baseColor = rc,
                    easeOutQuad = true
                });
            }

            Sprite burst = impactBurstSprite != null ? impactBurstSprite : impactStarSprite;
            if (burst != null)
            {
                // Inked 6-point kinetic burst uses Sprites/Default for razor-sharp manga readability!
                var sr = RentFxRenderer("Fx_ImpactBurst", burst, additive: false, SortingOrder.CombatVfx + 2);
                sr.transform.position = pos;
                float rot = UnityEngine.Random.Range(0f, 360f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, rot);
                Color c = isCrit ? new Color(1f, 0.88f, 0.34f, 0.98f) : new Color(color.r, color.g, color.b, isHeavy ? 0.95f : 0.88f);
                sr.color = c;

                float s = isCrit ? 0.34f : (isHeavy ? 0.28f : 0.21f);
                Vector3 s0 = Vector3.one * (s * 0.48f);
                Vector3 s1 = Vector3.one * (s * 1.18f);
                sr.transform.localScale = s0;

                _activeFx.Add(new TransientFx
                {
                    tf = sr.transform,
                    sr = sr,
                    duration = hasHandPaintedBurst ? (isCrit ? 0.30f : (isHeavy ? 0.26f : 0.22f)) : (isCrit ? 0.20f : 0.16f),
                    startScale = s0,
                    endScale = s1,
                    startRotZ = rot,
                    endRotZ = rot + (hasHandPaintedBurst ? 4f : 14f),
                    baseColor = c,
                    easeOutQuad = true,
                    flipbookFrames = impactBurstSeq,
                    flipbookWeights = hasHandPaintedBurst ? new[] { 0.16f, 0.34f, 0.30f, 0.20f } : null,
                    alphaHoldUntil = hasHandPaintedBurst ? 0.70f : 0f,
                    resetFlipX = true
                });
            }

            EmitDirectionalSparks(pos, hitDir, isCrit ? new Color(1f, 0.88f, 0.26f, 1f) : color, isCrit ? 11 : (isHeavy ? 9 : 5));
            if (hasHandPaintedBurst && (isHeavy || isCrit))
            {
                EmitFlameEmbers(pos, new Color(1f, 0.58f, 0.20f, 0.90f), isCrit ? 7 : 5);
                EmitDustPuff(pos + Vector3.down * 0.18f, isCrit ? 5 : 3, new Color(0.55f, 0.42f, 0.34f, 0.42f));
            }
        }

        public void SpawnMuzzleFlash(Vector3 pos, int dir, Color color)
        {
            Sprite mSpr = muzzleFlashSprite != null ? muzzleFlashSprite : impactStarSprite;
            if (mSpr == null) return;
            int f = dir >= 0 ? 1 : -1;
            var sr = RentFxRenderer("Fx_MuzzleFlash", mSpr, additive: true, SortingOrder.CombatVfx + 3);
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.identity;
            sr.color = new Color(color.r, color.g, color.b, 0.95f);

            Vector3 s0 = new Vector3(f * 0.24f, 0.20f, 1f);
            Vector3 s1 = new Vector3(f * 0.40f, 0.30f, 1f);
            sr.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = 0.07f,
                startScale = s0,
                endScale = s1,
                baseColor = sr.color,
                easeOutQuad = true
            });
        }

        public void SpawnShockwaveRing(Vector3 pos, Color color, float endScale = 2.6f, float duration = 0.24f, bool flatGround = false)
        {
            Sprite spr = flatGround
                ? (dustRingSprite != null ? dustRingSprite : shockWaveSprite)
                : (shockWaveSprite != null ? shockWaveSprite : ringSprite);
            if (spr == null) return;

            if (flatGround) EmitDustPuff(pos, 6);

            var sr = RentFxRenderer("Fx_Shockwave", spr, additive: true, flatGround ? SortingOrder.GroundDecals + 2 : SortingOrder.CombatVfx);
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.identity;
            // Restrained alpha so rings never look like opaque yellow donuts!
            color.a = Mathf.Clamp(color.a * (flatGround ? 0.34f : 0.30f), 0.08f, 0.34f);
            sr.color = color;

            float norm = flatGround ? 0.30f : 0.17f;
            Vector3 s0 = (flatGround ? new Vector3(endScale * 0.35f, endScale * 0.35f, 1f) : Vector3.one * (endScale * 0.25f)) * norm;
            Vector3 s1 = (flatGround ? new Vector3(endScale, endScale, 1f) : Vector3.one * endScale) * norm;
            sr.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = duration,
                startScale = s0,
                endScale = s1,
                baseColor = color,
                easeOutQuad = true,
                flipbookFrames = flatGround ? dustRingSeq : shockWaveSeq
            });
        }

        public void SpawnLuoSkillQuake(Vector3 groundPos, float scale = 1.65f)
        {
            SpawnGroundCrater(groundPos, scale * 1.15f);
            SpawnShockwaveRing(groundPos + Vector3.up * 0.14f, new Color(1f, 0.72f, 0.18f, 0.85f), scale * 2.15f, 0.34f, flatGround: true);
            EmitDustPuff(groundPos + Vector3.up * 0.10f, 10, new Color(0.76f, 0.66f, 0.52f, 0.68f));
            EmitFlameEmbers(groundPos + Vector3.up * 0.38f, new Color(1f, 0.54f, 0.14f, 0.96f), 14);
            EmitRockDebris(groundPos + Vector3.up * 0.18f, 14);
            AddTrauma(0.45f);

            if (hitRingSharpSprite != null)
            {
                var ringSr = RentFxRenderer("Fx_QuakeSharpRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 2, matOverride: energyScrollVfxMaterial);
                ringSr.transform.position = groundPos + Vector3.up * 0.22f;
                ringSr.transform.rotation = Quaternion.identity;
                Color rc = new Color(1f, 0.78f, 0.26f, 0.55f);
                ringSr.color = rc;
                Vector3 rs0 = new Vector3(scale * 0.22f, scale * 0.12f, 1f);
                Vector3 rs1 = new Vector3(scale * 0.85f, scale * 0.36f, 1f);
                ringSr.transform.localScale = rs0;
                _activeFx.Add(new TransientFx
                {
                    tf = ringSr.transform,
                    sr = ringSr,
                    duration = 0.28f,
                    startScale = rs0,
                    endScale = rs1,
                    baseColor = rc,
                    easeOutQuad = true
                });
            }

            if (luoSkillQuakeSprite == null) return;
            var sr = RentFxRenderer("Fx_LuoSkillQuake", luoSkillQuakeSprite, additive: false, SortingOrder.GroundDecals + 6);
            sr.transform.position = groundPos + Vector3.up * 0.18f;
            sr.transform.rotation = Quaternion.identity;
            sr.color = Color.white;

            Vector3 s0 = new Vector3(scale * 0.25f, scale * 0.25f, 1f);
            Vector3 s1 = new Vector3(scale * 0.55f, scale * 0.52f, 1f);
            sr.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = 0.52f,
                startScale = s0,
                endScale = s1,
                baseColor = Color.white,
                easeOutQuad = true,
                flipbookFrames = luoSkillQuakeSeq
            });
        }

        public void SpawnXiaWindVortex(Vector3 groundPos, float scale = 1.55f)
        {
            SpawnShockwaveRing(groundPos + Vector3.up * 0.16f, new Color(0.32f, 0.96f, 0.78f, 0.85f), scale * 1.95f, 0.36f, flatGround: true);
            EmitDustPuff(groundPos + Vector3.up * 0.10f, 9, new Color(0.62f, 0.96f, 0.86f, 0.65f));
            EmitDirectionalSparks(groundPos + Vector3.up * 0.55f, 1, new Color(0.45f, 1.0f, 0.86f, 0.95f), 10);
            EmitWindSwirl(groundPos + Vector3.up * 0.25f, 12);

            if (windRibbonSprite != null)
            {
                var ribMat = energyScrollVfxMaterial != null ? energyScrollVfxMaterial : _cachedAdditiveBase;
                for (int layer = 0; layer < 2; layer++)
                {
                    var rSr = RentFxRenderer($"Fx_WindRibbon_{layer}", windRibbonSprite, additive: true, SortingOrder.CombatVfx + 2 + layer, matOverride: ribMat);
                    rSr.transform.position = groundPos + Vector3.up * (0.28f + layer * 0.34f);
                    rSr.transform.rotation = Quaternion.Euler(0f, 0f, layer * 90f);
                    Color rc = layer == 0 ? new Color(0.28f, 0.98f, 0.80f, 0.92f) : new Color(0.72f, 1.0f, 0.94f, 0.86f);
                    rSr.color = rc;
                    Vector3 rs0 = new Vector3(scale * 0.36f, scale * (0.20f + layer * 0.04f), 1f);
                    Vector3 rs1 = new Vector3(scale * (1.24f - layer * 0.18f), scale * (0.56f - layer * 0.08f), 1f);
                    rSr.transform.localScale = rs0;
                    _activeFx.Add(new TransientFx
                    {
                        tf = rSr.transform,
                        sr = rSr,
                        duration = 0.54f,
                        startScale = rs0,
                        endScale = rs1,
                        startRotZ = layer * 90f,
                        endRotZ = layer == 0 ? 420f : -360f,
                        baseColor = rc,
                        easeOutQuad = true
                    });
                }
            }

            if (xiaWindVortexSprite == null) return;
            var sr = RentFxRenderer("Fx_XiaWindVortex", xiaWindVortexSprite, additive: false, SortingOrder.CombatVfx + 1);
            sr.transform.position = groundPos + Vector3.up * 0.42f;
            sr.transform.rotation = Quaternion.identity;
            sr.color = new Color(1f, 1f, 1f, 0.96f);

            Vector3 s0 = new Vector3(scale * 0.32f, scale * 0.32f, 1f);
            Vector3 s1 = new Vector3(scale * 0.42f, scale * 0.42f, 1f);
            sr.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = 0.58f,
                startScale = s0,
                endScale = s1,
                startRotZ = 0f,
                endRotZ = 0f,
                baseColor = new Color(1f, 1f, 1f, 0.96f),
                easeOutQuad = true,
                flipbookFrames = xiaWindVortexSeq
            });
        }

        public void SpawnZhuoBlinkSlash(Vector3 startPos, Vector3 endPos, SpriteRenderer zhuoSr, float aoeRadius)
        {
            Vector3 a = startPos + Vector3.up * 0.92f;
            Vector3 b = endPos + Vector3.up * 0.92f;
            Vector3 delta = b - a;
            float dist = Mathf.Max(0.8f, delta.magnitude);
            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            // 1. Single stretched razor crimson blink beam using custom energy scroll shader
            if (blinkBeamSprite != null)
            {
                var mat = energyScrollVfxMaterial != null ? energyScrollVfxMaterial : _cachedAdditiveBase;
                var beamSr = RentFxRenderer("Fx_ZhuoBlinkBeam", blinkBeamSprite, additive: true, SortingOrder.CombatVfx + 3, matOverride: mat);
                beamSr.transform.position = (a + b) * 0.5f;
                beamSr.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                Color bc = new Color(1f, 0.28f, 0.38f, 1f);
                beamSr.color = bc;
                float lenScale = (dist * 100f) / Mathf.Max(1f, blinkBeamSprite.rect.width);
                Vector3 bs0 = new Vector3(lenScale * 1.04f, 0.68f, 1f);
                Vector3 bs1 = new Vector3(lenScale * 1.08f, 0.14f, 1f);
                beamSr.transform.localScale = bs0;
                _activeFx.Add(new TransientFx
                {
                    tf = beamSr.transform,
                    sr = beamSr,
                    duration = 0.26f,
                    startScale = bs0,
                    endScale = bs1,
                    baseColor = bc,
                    easeOutQuad = true,
                    flipbookFrames = blinkBeamSeq
                });
            }

            // 2. Three fading crimson ninja afterimages along blink trajectory
            if (zhuoSr != null)
            {
                float[] us = { 0.0f, 0.35f, 0.70f };
                for (int i = 0; i < us.Length; i++)
                {
                    Vector3 ghostPos = Vector3.Lerp(startPos, endPos, us[i]);
                    float alpha = Mathf.Lerp(0.45f, 0.80f, us[i]);
                    SpawnAfterimageAt(zhuoSr, ghostPos, new Color(1f, 0.24f, 0.36f, alpha), 0.24f + i * 0.05f);
                }
            }

            // 3. Razor anime X-cross slash flash + crimson flipbook + kinetic AoE ring at landing point
            if (crossSlashSprite != null)
            {
                var xSr = RentFxRenderer("Fx_ZhuoCrossSlash", crossSlashSprite, additive: true, SortingOrder.CombatVfx + 4);
                xSr.transform.position = b;
                xSr.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-10f, 10f));
                Color xc = new Color(1f, 0.32f, 0.42f, 1f);
                xSr.color = xc;
                Vector3 xs0 = Vector3.one * 0.42f;
                Vector3 xs1 = Vector3.one * 1.08f;
                xSr.transform.localScale = xs0;
                _activeFx.Add(new TransientFx
                {
                    tf = xSr.transform,
                    sr = xSr,
                    duration = 0.26f,
                    startScale = xs0,
                    endScale = xs1,
                    baseColor = xc,
                    easeOutQuad = true,
                    flipbookFrames = crossSlashSeq
                });
            }

            SpawnHitImpact(b, delta.x >= 0f ? 1 : -1, new Color(1f, 0.22f, 0.34f, 1f), isHeavy: true, isCrit: true);
            if (hitRingSharpSprite != null)
            {
                var lrSr = RentFxRenderer("Fx_ZhuoLandingRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 1);
                lrSr.transform.position = endPos + Vector3.up * 0.16f;
                lrSr.transform.rotation = Quaternion.identity;
                Color lc = new Color(1f, 0.30f, 0.40f, 0.90f);
                lrSr.color = lc;
                Vector3 ls0 = new Vector3(0.32f, 0.14f, 1f);
                Vector3 ls1 = new Vector3(aoeRadius * 0.56f, aoeRadius * 0.24f, 1f);
                lrSr.transform.localScale = ls0;
                _activeFx.Add(new TransientFx
                {
                    tf = lrSr.transform,
                    sr = lrSr,
                    duration = 0.30f,
                    startScale = ls0,
                    endScale = ls1,
                    baseColor = lc,
                    easeOutQuad = true
                });
            }
            EmitDirectionalSparks(b, delta.x >= 0f ? 1 : -1, new Color(1f, 0.35f, 0.45f, 1f), 14);
        }

        public void SpawnShieldBreakBurst(Vector3 pos)
        {
            EmitShieldShards(pos, 16);
            if (hitRingSharpSprite != null)
            {
                var rsSr = RentFxRenderer("Fx_ShieldBreakRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 4);
                rsSr.transform.position = pos;
                Color rc = new Color(0.55f, 0.92f, 1f, 0.96f);
                rsSr.color = rc;
                Vector3 r0 = Vector3.one * 0.18f;
                Vector3 r1 = Vector3.one * 0.95f;
                rsSr.transform.localScale = r0;
                _activeFx.Add(new TransientFx
                {
                    tf = rsSr.transform,
                    sr = rsSr,
                    duration = 0.24f,
                    startScale = r0,
                    endScale = r1,
                    baseColor = rc,
                    easeOutQuad = true
                });
            }
            TriggerHitstop(0.08f);
            AddTrauma(0.38f);
        }

        public void SpawnGroundCrater(Vector3 pos, float scale = 1.2f)
        {
            if (scorchCrackSprite == null) return;
            GameObject go;
            if (_craterQueue.Count >= 14)
            {
                go = _craterQueue.Dequeue();
                if (go == null) go = new GameObject("GroundCrater");
            }
            else
            {
                go = new GameObject("GroundCrater");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = scorchCrackSprite;
                sr.sortingOrder = SortingOrder.GroundDecals + 1;
            }
            go.transform.SetParent(transform, true);
            go.transform.position = pos + Vector3.up * 0.03f;
            go.transform.localScale = new Vector3(scale * 0.42f, scale * 0.14f, 1f);
            var rend = go.GetComponent<SpriteRenderer>();
            rend.sprite = scorchCrackSprite;
            rend.color = new Color(0.10f, 0.08f, 0.07f, 0.62f);
            _craterQueue.Enqueue(go);
        }

        public void SpawnBloodBurst(Vector3 hitPos, int dir, int droplets = 6, float groundY = -2.25f)
        {
            Sprite splat = bloodSplatSprite != null ? bloodSplatSprite : circleSprite;
            if (splat == null) return;

            Color brickRed = new Color(0.56f, 0.08f, 0.09f, 0.52f);
            int count = Mathf.Clamp(droplets, 2, 5);
            for (int i = 0; i < count; i++)
            {
                var sr = RentFxRenderer("Fx_BloodSplat", splat, additive: false, SortingOrder.CombatVfx - 2);
                sr.transform.position = hitPos + new Vector3(UnityEngine.Random.Range(-0.18f, 0.18f), UnityEngine.Random.Range(-0.18f, 0.22f), 0f);
                float rot = UnityEngine.Random.Range(0f, 360f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, rot);
                sr.color = brickRed;
                float sz = UnityEngine.Random.Range(0.10f, 0.20f);
                Vector3 sc = new Vector3(sz, sz, 1f);
                sr.transform.localScale = sc;

                Vector2 vel = new Vector2(
                    dir * UnityEngine.Random.Range(1.8f, 4.8f) + UnityEngine.Random.Range(-0.7f, 0.7f),
                    UnityEngine.Random.Range(1.8f, 4.8f));

                _activeFx.Add(new TransientFx
                {
                    tf = sr.transform,
                    sr = sr,
                    velocity = vel,
                    gravity = 15f,
                    groundY = groundY + UnityEngine.Random.Range(-0.12f, 0.10f),
                    spawnPuddle = i == 0,
                    duration = 0.42f,
                    startScale = sc,
                    endScale = sc * 1.15f,
                    startRotZ = rot,
                    endRotZ = rot + UnityEngine.Random.Range(-40f, 40f),
                    baseColor = brickRed
                });
            }
        }

        private void SpawnGroundPuddle(Vector3 pos)
        {
            Sprite splat = bloodSplatSprite != null ? bloodSplatSprite : circleSprite;
            if (splat == null) return;
            GameObject go;
            if (_puddleQueue.Count >= CombatTuning.MaxBloodPuddles)
            {
                go = _puddleQueue.Dequeue();
                if (go == null) go = new GameObject("BloodPuddle");
            }
            else
            {
                go = new GameObject("BloodPuddle");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = splat;
                sr.sortingOrder = SortingOrder.GroundDecals;
            }

            go.transform.SetParent(transform, true);
            go.transform.position = pos;
            float w = UnityEngine.Random.Range(0.18f, 0.30f);
            go.transform.localScale = new Vector3(w, w * 0.32f, 1f);
            var rend = go.GetComponent<SpriteRenderer>();
            rend.sprite = splat;
            rend.color = new Color(0.42f, 0.06f, 0.07f, UnityEngine.Random.Range(0.32f, 0.48f));
            _puddleQueue.Enqueue(go);
        }

        private void TickTransientFx(float dt)
        {
            for (int i = _activeFx.Count - 1; i >= 0; i--)
            {
                var fx = _activeFx[i];
                if (fx.sr == null || fx.tf == null)
                {
                    _activeFx.RemoveAt(i);
                    continue;
                }

                fx.elapsed += dt;
                float t = Mathf.Clamp01(fx.elapsed / Mathf.Max(0.01f, fx.duration));
                float et = fx.easeOutQuad ? (1f - (1f - t) * (1f - t)) : t;

                if (fx.gravity > 0f)
                {
                    fx.velocity.y -= fx.gravity * dt;
                    fx.tf.position += (Vector3)(fx.velocity * dt);
                    if (fx.tf.position.y <= fx.groundY)
                    {
                        if (fx.spawnPuddle)
                            SpawnGroundPuddle(new Vector3(fx.tf.position.x, fx.groundY, 0f));
                        ReturnFxRenderer(fx.sr);
                        _activeFx.RemoveAt(i);
                        continue;
                    }
                }

                if (fx.flipbookFrames != null && fx.flipbookFrames.Length > 0)
                {
                    int fi;
                    if (fx.flipbookWeights != null && fx.flipbookWeights.Length == fx.flipbookFrames.Length)
                    {
                        float acc = 0f;
                        fi = fx.flipbookFrames.Length - 1;
                        for (int k = 0; k < fx.flipbookWeights.Length; k++)
                        {
                            acc += fx.flipbookWeights[k];
                            if (t < acc) { fi = k; break; }
                        }
                    }
                    else
                    {
                        fi = Mathf.Clamp(Mathf.FloorToInt(t * fx.flipbookFrames.Length), 0, fx.flipbookFrames.Length - 1);
                    }
                    if (fx.flipbookFrames[fi] != null)
                        fx.sr.sprite = fx.flipbookFrames[fi];
                }

                fx.tf.localScale = Vector3.Lerp(fx.startScale, fx.endScale, et);
                if (Mathf.Abs(fx.endRotZ - fx.startRotZ) > 0.01f)
                    fx.tf.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fx.startRotZ, fx.endRotZ, et));

                Color c = fx.baseColor;
                float alphaMul = fx.alphaHoldUntil > 0f
                    ? (t <= fx.alphaHoldUntil ? 1f : 1f - Mathf.Pow((t - fx.alphaHoldUntil) / Mathf.Max(0.01f, 1f - fx.alphaHoldUntil), 2f))
                    : 1f - t * t;
                c.a = fx.baseColor.a * Mathf.Clamp01(alphaMul);
                fx.sr.color = c;

                if (fx.elapsed >= fx.duration)
                {
                    ReturnFxRenderer(fx.sr);
                    _activeFx.RemoveAt(i);
                }
                else
                {
                    _activeFx[i] = fx;
                }
            }
        }
    }
}
