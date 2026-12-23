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
        public Material arcClipVfxMaterial; // v29: slash arc cut at enemy contact plane
        public Sprite zhuoInkDashSprite;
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

        [Header("V32 Complete Remaining VFX Sprites")]
        public Sprite zhuoInkRingSprite;
        public Sprite healAuraSprite;

        [Header("Ailisi Flipbook Sequences (multi-frame VFX)")]
        public Sprite[] slashLightSeq;
        public Sprite[] slashHeavySeq;
        public Sprite[] slashSpinSeq;
        public Sprite[] impactBurstSeq;
        public Sprite[] dustRingSeq;
        public Sprite[] shockWaveSeq;
        public Sprite[] healAuraSeq;
        public Sprite[] luoSkillQuakeSeq;
        public Sprite[] bossRuneCircleSeq;
        public Sprite[] zhuoInkDashSeq;
        public Sprite xiaTornadoSprite;
        public Sprite[] xiaTornadoSeq;
        public Sprite xiaFistImpactSprite;
        public Sprite[] xiaFistImpactSeq;

        [Header("v25-sample Zhuo Ink VFX (body-clipped arcs, 6-frame)")]
        public Sprite zhuoArcDownSprite;
        public Sprite[] zhuoArcDownSeq;
        public Sprite zhuoArcUpSprite;
        public Sprite[] zhuoArcUpSeq;

        [Header("v31-sample Luo Hammer Arc VFX (amber wedge, 6-frame)")]
        public Sprite luoArcSweepSprite;
        public Sprite[] luoArcSweepSeq;
        public Sprite luoArcRiseSprite;
        public Sprite[] luoArcRiseSeq;
        public Sprite luoChargeAuraSprite;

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
            public float flipbookLoopFps; // >0: loop frames at this fps instead of mapping to duration
            public float delay; // seconds before first frame shows (elapsed starts negative)
            public Vector3 startPos; // v28: optional position drift (arc follows blade)
            public Vector3 endPos;
            public bool hasDrift;
            public bool growByPeak; // v29: reach full scale by peak frame (et 0.75)
            public Vector3 contactSparkPos; // v30: sparks at arc truncation point
            public int contactSparkDir;
            public float contactSparkAt; // t threshold, 0 = none
            public bool contactSparkFired;
            public Color contactSparkColor;
            public int contactSparkCount; // v32: per-attack spark count, 0 = default 8
            public float contactBurstScale; // v34: >0 = weapon-hit explosion diffusion at contact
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
                SortingOrder.Projectiles + 5, 0.10f, 0.20f, 0.14f, 0.26f, 5.5f, 10.5f, 0.65f, 180,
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

        public void EmitRockDebris(Vector3 pos, int count = 14, int reboundDir = 0)
        {
            if (_rockDebrisPs == null) return;
            int n = Mathf.Clamp(count, 4, 24);
            for (int i = 0; i < n; i++)
            {
                float vx = reboundDir != 0 ? reboundDir * UnityEngine.Random.Range(1.2f, 5.6f) : UnityEngine.Random.Range(-5.6f, 5.6f);
                float vy = UnityEngine.Random.Range(4.2f, 8.8f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(reboundDir != 0 ? reboundDir * UnityEngine.Random.Range(0.05f, 0.45f) : UnityEngine.Random.Range(-0.9f, 0.9f), UnityEngine.Random.Range(0.05f, 0.25f), 0f),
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

        public void EmitDustPuff(Vector3 pos, int count = 5, Color? tint = null, int reboundDir = 0)
        {
            if (_dustPuffPs == null) return;
            Color col = tint ?? new Color(0.80f, 0.70f, 0.56f, 0.52f);
            int n = Mathf.Clamp(count, 2, 14);
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(reboundDir != 0 ? reboundDir * UnityEngine.Random.Range(0.05f, 0.35f) : UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0.02f, 0.16f), 0f),
                    velocity = new Vector3(reboundDir != 0 ? reboundDir * UnityEngine.Random.Range(0.4f, 1.8f) : UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(0.45f, 1.6f), 0f),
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

        public void EmitFlameEmbers(Vector3 pos, Color color, int count = 4, int reboundDir = 0)
        {
            if (_emberSteamPs == null) return;
            int n = Mathf.Clamp(count, 1, 16);
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(reboundDir != 0 ? reboundDir * UnityEngine.Random.Range(0.05f, 0.34f) : UnityEngine.Random.Range(-0.34f, 0.34f), UnityEngine.Random.Range(-0.28f, 0.42f), 0f),
                    velocity = new Vector3(reboundDir != 0 ? reboundDir * UnityEngine.Random.Range(0.2f, 1.4f) : UnityEngine.Random.Range(-0.9f, 0.9f), UnityEngine.Random.Range(1.2f, 3.0f), 0f),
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

        // ---- v17 game-feel tiers (skill: game-feel / unity-game-feel) ----
        // One entry for normal-attack hit feedback. Medium tier per skill:
        // hit-stop 0.04-0.06s, trauma 0.30-0.50, particles 6-12, white flash.
        // Skills keep their existing large-tier calls untouched.
        private readonly struct HitFeedbackProfile
        {
            public readonly float Hitstop, Trauma, PitchOffset;
            public readonly int Particles;
            public HitFeedbackProfile(float h, float t, int particles, float pitch)
            { Hitstop = h; Trauma = t; Particles = particles; PitchOffset = pitch; }
        }

        private static HitFeedbackProfile NormalHitProfile(CharacterFormId form, bool finisher) => form switch
        {
            // Luo hammer: heaviest. Zhuo: light/fast. Xia wind: pushy mid.
            // Xia classic fists: short and dry.
            CharacterFormId.LuoClassic => finisher ? new HitFeedbackProfile(0.060f, 0.50f, 12, -0.10f)
                                                    : new HitFeedbackProfile(0.055f, 0.45f, 11, -0.08f),
            CharacterFormId.ZhuoNinja => finisher ? new HitFeedbackProfile(0.045f, 0.35f, 9, 0.10f)
                                                  : new HitFeedbackProfile(0.040f, 0.30f, 7, 0.08f),
            CharacterFormId.XiaWind => finisher ? new HitFeedbackProfile(0.050f, 0.40f, 12, 0.04f)
                                                : new HitFeedbackProfile(0.045f, 0.35f, 10, 0.02f),
            CharacterFormId.XiaClassic => finisher ? new HitFeedbackProfile(0.045f, 0.38f, 10, -0.04f)
                                                   : new HitFeedbackProfile(0.040f, 0.32f, 8, -0.02f),
            _ => new HitFeedbackProfile(0.045f, 0.35f, 8, 0f),
        };

        /// <summary>Fire the whole medium-tier bundle once per landed normal hit.</summary>
        public void PlayNormalHitFeedback(CharacterFormId form, bool finisher)
        {
            var p = NormalHitProfile(form, finisher);
            TriggerHitstop(p.Hitstop);   // realtime deadline: overlaps extend, never cut short
            _trauma = Mathf.Max(_trauma, p.Trauma); // cap at profile: multi-projectile hits don't stack into large tier
        }

        public static int NormalHitParticles(CharacterFormId form, bool finisher)
            => NormalHitProfile(form, finisher).Particles;

        public static float NormalHitPitchOffset(CharacterFormId form, bool finisher)
            => NormalHitProfile(form, finisher).PitchOffset;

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
            sr.SetPropertyBlock(null);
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
            var slashMat = _cachedAdditiveBase;
            var sr = RentFxRenderer("Fx_Slash", spr, additive: true, SortingOrder.CombatVfx + 1, matOverride: slashMat);
            sr.transform.position = pos;
            float baseAng = tiltDeg * dir;
            float sweep = 8f;
            float startAng = baseAng + sweep * dir;
            float endAng = baseAng - sweep * dir;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, startAng);

            // Hand-painted light slash already carries its white-hot/cyan palette;
            // multiplying it by a caller tint would muddy the brushwork.
            color = new Color(1f, 1f, 1f, color.a);
            color.a = Mathf.Clamp01(color.a * 0.82f);
            sr.color = color;

            float baseSc = isSpin ? scale * 0.24f : (isHeavy ? scale * 0.24f : scale * 0.22f);
            bool handPaintedLight = true;
            Vector3 s0 = new Vector3(dir * baseSc * (handPaintedLight ? 0.92f : 0.72f), baseSc * (handPaintedLight ? 0.92f : 0.72f), 1f);
            Vector3 s1 = new Vector3(dir * baseSc * (handPaintedLight ? 1.06f : 1.24f), baseSc * (handPaintedLight ? 1.02f : 1.16f), 1f);
            sr.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = isSpin ? 0.18f : 0.12f,
                startScale = s0,
                endScale = s1,
                startRotZ = startAng,
                endRotZ = endAng,
                baseColor = color,
                easeOutQuad = true,
                flipbookFrames = slashSeq,
                flipbookWeights = slashSeq != null && slashSeq.Length >= 6 ? new[] { 0.14f, 0.24f, 0.24f, 0.18f, 0.12f, 0.08f } : new[] { 0.18f, 0.34f, 0.30f, 0.18f },
                alphaHoldUntil = handPaintedLight ? 0.68f : 0f
            });
            EmitDirectionalSparks(pos + new Vector3(dir * 0.25f, 0f, 0f), dir, color, isHeavy ? 6 : 3);
        }



        // v29-sample: Zhuo ink-arc normal-attack VFX. Peak arc width back
        // to the aligned 1.45u (v28 overshot to ~1.79u): step1 scale
        // 0.297 (488px content), step2 scale 0.309 (470px content), both
        // at 100PPU. Anchors/tilts re-aimed so the band follows the blade:
        // step1 front tip lands on the shield face with the white core
        // under the blade tip; step2 arc top tip meets the raised hand
        // and the band sweeps down-forward (v28 arc sat low in front,
        // disconnected from the overhead blade). Bright scarlet band
        // (grayscale-readable) and drift+grow+rotate from v28 kept.
        // Volume collision: the arc is clipped at the first enemy
        // body/shield face in the swing direction (see ApplyArcClip);
        // a whiff with no enemy in reach renders the full arc.
        // 6 frames over 300ms, peak held 55ms; hero lunges ~0.45u by the
        // peak, so spawn-relative x = peak-relative x + 0.45 - drift*0.75.
        // Step 3 keeps original kunai + trail.
        public void SpawnNormalAttackVfx(CharacterFormId form, int step, Vector3 pos, int facing)
        {
            int dir = facing >= 0 ? 1 : -1;
            if (form == CharacterFormId.LuoClassic)
            {
                SpawnLuoNormalAttackVfx(step, pos, dir);
                return;
            }
            if (form != CharacterFormId.ZhuoNinja) return;
            if (step == 0)
                SpawnInkArcSeq(zhuoArcDownSprite, zhuoArcDownSeq,
                    pos + new Vector3(dir * 1.12f, 1.39f, 0f), dir, 0.297f,
                    startTiltDeg: 30f, endTiltDeg: 2f, facing: dir,
                    drift: new Vector2(dir * 0.55f, -0.30f), clipOrigin: pos);
            else if (step == 1)
                // v30: v29 arc stopped short of the shield and the hit
                // sparks floated on it disconnected. Peak center moved
                // forward (spawn 1.24 + drift 0.55) and tilt steepened
                // (30->52deg) so the band front reaches the shield face
                // and is truncated there, top tip still at the hand;
                // contact sparks fire at the truncation point on the
                // peak frame. Whiff (no enemy in reach) = full arc.
                SpawnInkArcSeq(zhuoArcUpSprite, zhuoArcUpSeq,
                    pos + new Vector3(dir * 1.24f, 1.00f, 0f), dir, 0.309f,
                    startTiltDeg: 30f, endTiltDeg: 52f, facing: dir,
                    drift: new Vector2(dir * 0.55f, 0.20f), clipOrigin: pos,
                    contactSparkYOffset: 0.23f);
            // step 2: original kunai + original trail, no extra layer.
        }


        // v41-sample: Luo hammer VFX, QC v40 76/100 fixes: burst
        // clip plane back AT shield face (was +0.25u inside shield,
        // feather .35, burst center rendered in shield), burst/star
        // centers attacker-side, wedge feather .12->.05 so flame
        // reaches face. v40: QC v39 72/100 fixes: wedge
        // centers re-aimed by measured core centroid so the white
        // core passes through the hammer head (ATK1 spawn .75,1.72
        // drift .42,-.24; ATK2 .74,2.14 drift .36,.26; ATK3 .70,1.08
        // drift .40,-.38 tilt -10) and the wedge now starts back at
        // the windup hammer position and drifts with the swing
        // instead of appearing at the shield early; growFrom .55
        // (was .8 pop-in); clip feather .12u soft truncation at the
        // shield face (was hard vertical cut). v39: QC v38 78/100
        // fixes: ATK2 wedge
        // center raised onto hammer-head trajectory (end .88,2.06,
        // white core through head, was core under head), burst y
        // raised to band/shield contact, clip face .60, contact
        // ring/star/impact shrunk so diffusion does not swallow
        // hammer head. v38: QC v37 64/100 fixes: ATK2 wedge
        // re-aimed so band passes through hammer head, ATK3 burst
        // lowered onto wedge band (no burst-arc gap), clip face at
        // shield visual edge 0.64u (was 0.48 inside shield, cut edge
        // floated on shield face), frontHalfU measured from wedge
        // content (was inflated 2.45-2.65, far whiff still clipped
        // and burst), contact burst flipped to rebound attacker-side.
        // v37-sample: Luo hammer normal-attack VFX, bound to hammer.
        // QC failed v36 (54/100): the hollow crescent arcs floated
        // beside / above the hammer, so hammer, arc and burst read as
        // three separate objects. Replaced with the existing solid
        // slash_heavy wedge (hand-painted, white-hot core, ember rear):
        // each wedge is centered on the strike-frame hammer head, its
        // thick band passes through the hammer, rear drags along the
        // swing path and the front truncates at the enemy shield face.
        // Whiff = full wedge, no burst/sparks. Weapon power comes from
        // the thick solid wedge + shield-front explosion diffusion +
        // rock/ember/dust particles. Rhythm: fast strike frames, long
        // peak hold, stepped dissipate (not uniform).
        private static readonly float[] LuoArcWeights =
            { 35f / 360f, 40f / 360f, 45f / 360f, 90f / 360f, 75f / 360f, 75f / 360f };

        private void SpawnLuoNormalAttackVfx(int step, Vector3 pos, int dir)
        {
            var spark = new Color(1f, 0.82f, 0.34f, 1f);
            // Fallback only if the builder did not wire slash_heavy.
            Sprite wedge = slashHeavySprite != null ? slashHeavySprite : luoArcSweepSprite;
            Sprite[] wedgeSeq = slashHeavySprite != null ? slashHeavySeq : luoArcSweepSeq;
            if (step == 0)
                // Horizontal cleave: strike hammer head ~(0.99, 1.43).
                // Wedge end center (0.98, 1.48), rotated near-horizontal;
                // band through hammer head, front clips at shield face.
                SpawnInkArcSeq(wedge, wedgeSeq,
                    pos + new Vector3(dir * 0.75f, 1.72f, 0f), dir, 0.48f,
                    startTiltDeg: 48f, endTiltDeg: 28f, facing: dir,
                    duration: 0.36f, scaleY: 0.34f,
                    drift: new Vector2(dir * 0.42f, -0.24f), clipOrigin: pos,
                    contactSparkYOffset: 0.04f, objName: "Fx_LuoHammerArc",
                    weights: LuoArcWeights, frontHalfU: 1.45f, sparkColor: spark, sparkDir: -dir,
                    contactSparkAtT: 0.33f, contactSparkCount: 22,
                    contactBurstScale: 1.05f, clipFaceOffset: 0.60f,
                    clipFeather: 0.05f, growFrom: 0.55f);
            else if (step == 1)
                // Uppercut: strike hammer head ~(0.97, 2.26). v39 wedge
                // end center (0.88, 2.06) on the rising hammer path so
                // the white core passes through the head (v38 center
                // 0.60,1.76 left the core under the head); burst sits
                // where the band meets the shield, front clips there.
                SpawnInkArcSeq(wedge, wedgeSeq,
                    pos + new Vector3(dir * 0.74f, 2.14f, 0f), dir, 0.41f,
                    startTiltDeg: 46f, endTiltDeg: 58f, facing: dir,
                    duration: 0.36f, scaleY: 0.28f,
                    drift: new Vector2(dir * 0.36f, 0.26f), clipOrigin: pos,
                    contactSparkYOffset: -0.36f, objName: "Fx_LuoHammerArc",
                    weights: LuoArcWeights, frontHalfU: 1.70f, sparkColor: spark, sparkDir: -dir,
                    contactSparkAtT: 0.33f, contactSparkCount: 22,
                    contactBurstScale: 1.05f, clipFaceOffset: 0.60f,
                    clipFeather: 0.05f, growFrom: 0.55f);
            else if (step == 2)
                // Overhead smash: strike hammer head ~(0.91, 0.78).
                // Native wedge diagonal already matches the down-swing;
                // end center (0.78, 0.88) wraps the hammer, tip stays
                // above ground on whiff, front clips at shield on hit.
                SpawnInkArcSeq(wedge, wedgeSeq,
                    pos + new Vector3(dir * 0.70f, 1.08f, 0f), dir, 0.40f,
                    startTiltDeg: 10f, endTiltDeg: -10f, facing: dir,
                    duration: 0.42f, scaleY: 0.30f,
                    drift: new Vector2(dir * 0.40f, -0.38f), clipOrigin: pos,
                    contactSparkYOffset: 0.065f, objName: "Fx_LuoHammerArc",
                    weights: LuoArcWeights, frontHalfU: 1.65f, sparkColor: spark, sparkDir: -dir,
                    contactSparkAtT: 0.33f, contactSparkCount: 26,
                    contactBurstScale: 1.30f, clipFaceOffset: 0.60f,
                    clipFeather: 0.05f, growFrom: 0.55f);
        }

        // v29 volume collision for slash arcs: find the nearest living
        // enemy in the swing direction whose body/shield face the arc
        // front would reach, and cut the arc at that face plane via the
        // Luo2/ArcClip shader. No enemy in reach = whiff, full arc.
        // Enemy front face offset 0.48u sits just outside the guard
        // shield face so no arc shows through the translucent shield.
        private bool ApplyArcClip(SpriteRenderer sr, Vector3 origin, int dir, float arcFrontX,
            out float contactX, float faceOffset = 0.48f, float clipFeather = 0.015f)
        {
            contactX = 0f;
            float clipX = 0f;
            bool found = false;
            foreach (var e in EnemyActor2D.ActiveEnemies)
            {
                if (e == null || e.IsDead || e.IsPacifiedNpc) continue;
                Vector3 ep = e.transform.position;
                float dx = (ep.x - origin.x) * dir;
                if (dx < 0.25f || dx > 2.60f) continue;
                if (Mathf.Abs(ep.y - origin.y) > 1.60f) continue;
                float faceX = ep.x - dir * faceOffset;
                // Only cut when the arc front actually reaches the face;
                // an enemy beyond the arc must not shorten a whiff.
                if ((arcFrontX - faceX) * dir < -0.05f) continue;
                if (!found || (faceX - clipX) * dir < 0f) { clipX = faceX; found = true; }
            }
            var mat = arcClipVfxMaterial;
            if (mat == null)
            {
                var sh = Shader.Find("Luo2/ArcClip");
                if (sh != null) mat = arcClipVfxMaterial = new Material(sh);
            }
            if (mat == null)
            {
                Debug.LogWarning("[GameFeelDirector] Luo2/ArcClip material missing; slash arc will not clip at enemies.");
                return false;
            }
            sr.sharedMaterial = mat;
            var mpb = new MaterialPropertyBlock();
            mpb.SetFloat("_ClipX", clipX);
            mpb.SetFloat("_ClipDir", found ? dir : 0f);
            mpb.SetFloat("_ClipFeather", clipFeather);
            // v40: Luo soft clip only truncates inside the shield
            // height band; above/below it the feather widens.
            bool banded = clipFeather > 0.05f;
            mpb.SetFloat("_ClipYMin", banded ? origin.y + 0.45f : -999f);
            mpb.SetFloat("_ClipYMax", banded ? origin.y + 2.35f : 999f);
            mpb.SetColor("_Color", Color.white);
            sr.SetPropertyBlock(mpb);
            contactX = clipX;
            return found;
        }

        // 6 frames / 300ms: 35+45+50+55(peak hold)+60+55 ms.
        private static readonly float[] ZhuoArcWeights =
            { 35f / 300f, 45f / 300f, 50f / 300f, 55f / 300f, 60f / 300f, 55f / 300f };

        private void SpawnInkArcSeq(Sprite spr, Sprite[] seq, Vector3 center, int dir,
            float scale, float startTiltDeg, float endTiltDeg,
            float delay = 0f, float duration = 0.30f,
            float scaleY = -1f, Color? tint = null, int facing = 1,
            Vector2 drift = default, Vector3? clipOrigin = null,
            float contactSparkYOffset = float.NaN,
            string objName = "Fx_ZhuoInkArc", float[] weights = null,
            float frontHalfU = 2.45f, Color? sparkColor = null, int sparkDir = 0,
            float contactSparkAtT = 0.45f, int contactSparkCount = 8,
            float contactBurstScale = 0f, float clipFaceOffset = 0.48f,
            float clipFeather = 0.015f, float growFrom = 0.8f)
        {
            if (spr == null) return;
            var sr = RentFxRenderer(objName, spr, additive: false,
                SortingOrder.CombatVfx + 1);
            sr.transform.position = center;
            // Tilt is authored for facing right and mirrored by facing
            // (dir carries the arc's own flip, e.g. step 2 mirrored arc).
            float startAng = startTiltDeg * facing;
            float endAng = endTiltDeg * facing;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, startAng);
            Color c = tint ?? new Color(0.97f, 0.95f, 0.96f, 0.97f);
            sr.color = c;
            // v29: arc grows 0.8x -> 1.0x reaching full size by the peak
            // frame (growByPeak remaps et) and drifts with the blade,
            // trajectory instead of a static stamp flipping frames.
            // scaleY < 0 means uniform; a signed scaleY flips vertically
            // (cross-slash stroke 1) or thins the band (stroke 2).
            float sy = scaleY < 0f && Mathf.Abs(scaleY + 1f) < 0.001f ? scale : scaleY;
            Vector3 s1 = new Vector3(dir * scale, sy, 1f);
            Vector3 s0 = new Vector3(dir * scale * growFrom, sy * growFrom, 1f);
            sr.transform.localScale = s0;
            sr.enabled = delay <= 0f;
            Vector3 contactSparkPos = default;
            float contactSparkAt = 0f;
            if (clipOrigin.HasValue)
            {
                // Arc front at full growth: center + drift + half the
                // 1.45u peak width in the facing direction.
                float frontX = center.x + drift.x + facing * scale * frontHalfU;
                // v30: when the arc is truncated at an enemy face and
                // contact sparks are requested, fire them at the
                // truncation point on the peak frame (t 0.45) so the
                // sparks sit where the band actually meets the shield
                // instead of floating on it. Whiff = no clip, no sparks.
                if (ApplyArcClip(sr, clipOrigin.Value, facing, frontX, out float contactX, clipFaceOffset, clipFeather)
                    && !float.IsNaN(contactSparkYOffset))
                {
                    contactSparkPos = new Vector3(contactX,
                        center.y + drift.y * 0.75f + contactSparkYOffset, 0f);
                    contactSparkAt = contactSparkAtT;
                }
            }
            _activeFx.Add(new TransientFx
            {
                tf = sr.transform, sr = sr, duration = duration, delay = delay,
                elapsed = -delay,
                startScale = s0, endScale = s1, baseColor = c,
                startPos = center, endPos = center + (Vector3)drift,
                hasDrift = drift.sqrMagnitude > 0.0001f, growByPeak = true,
                startRotZ = startAng, endRotZ = endAng,
                easeOutQuad = true, flipbookFrames = seq,
                flipbookWeights = seq != null && seq.Length == 6
                    ? (weights ?? ZhuoArcWeights) : null,
                alphaHoldUntil = 0.78f, resetFlipX = true,
                contactSparkPos = contactSparkPos,
                contactSparkDir = sparkDir != 0 ? sparkDir : facing,
                contactSparkAt = contactSparkAt,
                contactSparkColor = sparkColor ?? new Color(1f, 0.72f, 0.28f, 1f),
                contactSparkCount = contactSparkCount,
                contactBurstScale = contactSparkAt > 0f ? contactBurstScale : 0f
            });
        }

        // Ailisi: Xia CLASSIC fist impact (amber, no wind). Directional, anchored at fist.
        public void SpawnXiaFistImpact(Vector3 pos, int facing, float scale = 1f)
        {
            int dir = facing >= 0 ? 1 : -1;
            Sprite spr = xiaFistImpactSprite;
            if (spr == null) return;
            var sr = RentFxRenderer("Fx_XiaFistImpact", spr, additive: true, SortingOrder.CombatVfx + 2);
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.identity;
            sr.color = new Color(1f, 1f, 1f, 0.92f);
            Vector3 s0 = new Vector3(dir * 0.20f * scale, 0.20f * scale, 1f);
            Vector3 s1 = new Vector3(dir * 0.34f * scale, 0.30f * scale, 1f);
            sr.transform.localScale = s0;
            _activeFx.Add(new TransientFx
            {
                tf = sr.transform, sr = sr, duration = 0.26f,
                startScale = s0, endScale = s1, baseColor = new Color(1f, 1f, 1f, 0.92f),
                easeOutQuad = true, flipbookFrames = xiaFistImpactSeq,
                flipbookWeights = xiaFistImpactSeq != null && xiaFistImpactSeq.Length == 6
                    ? new[] { 0.12f, 0.20f, 0.28f, 0.18f, 0.12f, 0.10f } : null,
                alphaHoldUntil = 0.65f, resetFlipX = true
            });
            EmitDirectionalSparks(pos, dir, new Color(1f, 0.72f, 0.28f, 1f), 4);
        }

        // Ailisi: Xia tornado (mini on combo 3rd hit, big on skill). Looping hand-painted frames.
        public void SpawnXiaTornado(Vector3 groundPos, float scale = 1f, float duration = 1.0f)
        {
            Sprite spr = xiaTornadoSprite;
            if (spr == null) return;
            SpawnShockwaveRing(groundPos + Vector3.up * 0.10f, new Color(0.32f, 0.96f, 0.78f, 0.80f),
                scale * 1.6f, 0.34f, flatGround: true);
            EmitDustPuff(groundPos + Vector3.up * 0.08f, 7, new Color(0.62f, 0.96f, 0.86f, 0.60f));
            EmitWindSwirl(groundPos + Vector3.up * 0.30f, 10);
            var sr = RentFxRenderer("Fx_XiaTornado", spr, additive: false, SortingOrder.CombatVfx + 1);
            // Tornado art: base at bottom of frame; anchor so base sits on groundPos
            sr.transform.position = groundPos + Vector3.up * (scale * 0.78f);
            sr.transform.rotation = Quaternion.identity;
            sr.color = new Color(1f, 1f, 1f, 0.97f);
            Vector3 s0 = new Vector3(scale * 0.30f, scale * 0.30f, 1f);
            Vector3 s1 = new Vector3(scale * 0.44f, scale * 0.44f, 1f);
            sr.transform.localScale = s0;
            _activeFx.Add(new TransientFx
            {
                tf = sr.transform, sr = sr, duration = Mathf.Max(0.3f, duration),
                startScale = s0, endScale = s1, baseColor = new Color(1f, 1f, 1f, 0.97f),
                easeOutQuad = true, flipbookFrames = xiaTornadoSeq,
                flipbookLoopFps = 9f, alphaHoldUntil = 0.82f, resetFlipX = true
            });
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

        // Hit feedback is small directional sparks only. The old stamped
        // impact-burst image is deleted: normal attacks rely on baked frame
        // trails + hitstop/shake/enemy flash/knockback/sfx (preview15).
        public void SpawnHitImpact(Vector3 pos, int hitDir, Color color, bool isHeavy = false, bool isCrit = false, int particleCount = 0)
        {
            EmitDirectionalSparks(pos, hitDir,
                isCrit ? new Color(1f, 0.88f, 0.26f, 1f) : color,
                particleCount > 0 ? particleCount : (isCrit ? 12 : (isHeavy ? 12 : 8)));
            if (isHeavy || isCrit)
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

            float norm = flatGround ? 0.18f : 0.12f;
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

        // v35: clip a contact-burst renderer at the shield face
        // plane (same shader/MPB as ApplyArcClip).
        private void ApplyBurstClip(SpriteRenderer sr, float clipX, int facing)
        {
            var mat = arcClipVfxMaterial;
            if (mat == null)
            {
                var sh = Shader.Find("Luo2/ArcClip");
                if (sh != null) mat = arcClipVfxMaterial = new Material(sh);
            }
            if (mat == null) return;
            sr.sharedMaterial = mat;
            var mpb = new MaterialPropertyBlock();
            mpb.SetFloat("_ClipX", clipX);
            mpb.SetFloat("_ClipDir", facing);
            mpb.SetFloat("_ClipFeather", 0.05f); // v41 burst truncates AT shield face, never inside
            mpb.SetColor("_Color", Color.white);
            sr.SetPropertyBlock(mpb);
        }

        // v34: Luo weapon-hit explosion diffusion. Amber sharp
        // ring expands from the contact point + gold impact burst
        // flipbook (shock-wave sprite is blue, tinting it amber
        // goes muddy, so it is not used here). Particles are
        // emitted by the caller at the same point.
        private void SpawnLuoContactBurst(Vector3 pos, float burstScale, int facing)
        {
            // v35: Lilia failed v34 - burst was centered on the shield
            // face at 3.7-4.6u wide, so half of it rendered inside /
            // behind the enemy. Ring/impact are now ~1.3u wide,
            // centered in front of the face, and clipped at the face
            // plane with the same ArcClip shader as the arc itself:
            // diffusion only ever shows on the attacker's side.
            Vector3 center = pos + new Vector3(-facing * 0.30f * burstScale, 0f, 0f); // v41 center attacker-side of face
            if (hitRingSharpSprite != null)
            {
                var ringSr = RentFxRenderer("Fx_LuoContactRing", hitRingSharpSprite,
                    additive: true, SortingOrder.CombatVfx + 2,
                    matOverride: arcClipVfxMaterial);
                ringSr.transform.position = center;
                ApplyBurstClip(ringSr, pos.x - facing * 0.01f, facing);
                ringSr.transform.rotation = Quaternion.identity;
                Color rc = new Color(1f, 0.78f, 0.26f, 0.85f);
                ringSr.color = rc;
                float end = 0.24f * burstScale; // v40 ring up: burst must read on shield face (QC)
                Vector3 rs0 = new Vector3(end * 0.25f, end * 0.25f, 1f);
                Vector3 rs1 = new Vector3(end, end, 1f);
                ringSr.transform.localScale = rs0;
                _activeFx.Add(new TransientFx
                {
                    tf = ringSr.transform, sr = ringSr, duration = 0.30f,
                    startScale = rs0, endScale = rs1, baseColor = rc,
                    easeOutQuad = true
                });
            }
            // v38: white star core at the contact point so the
            // burst reads as an impact on the shield face, not
            // just more wedge flame (QC v38: burst unrecognizable).
            if (impactStarSprite != null)
            {
                var starSr = RentFxRenderer("Fx_LuoContactStar", impactStarSprite,
                    additive: true, SortingOrder.CombatVfx + 3,
                    matOverride: arcClipVfxMaterial);
                starSr.transform.position = pos + new Vector3(-facing * 0.12f, 0f, 0f); // v41 star center in front of shield
                ApplyBurstClip(starSr, pos.x - facing * 0.01f, facing);
                starSr.transform.rotation = Quaternion.identity;
                Color sc = new Color(1f, 0.92f, 0.70f, 0.95f);
                starSr.color = sc;
                float send = 0.22f * burstScale;
                Vector3 ss0 = new Vector3(send * 0.4f, send * 0.4f, 1f);
                Vector3 ss1 = new Vector3(send, send, 1f);
                starSr.transform.localScale = ss0;
                _activeFx.Add(new TransientFx
                {
                    tf = starSr.transform, sr = starSr, duration = 0.22f,
                    startScale = ss0, endScale = ss1, baseColor = sc,
                    easeOutQuad = true
                });
            }
            if (impactBurstSprite != null)
            {
                var sr = RentFxRenderer("Fx_LuoContactBurst", impactBurstSprite,
                    additive: false, SortingOrder.CombatVfx + 2,
                    matOverride: arcClipVfxMaterial);
                sr.transform.position = center;
                ApplyBurstClip(sr, pos.x - facing * 0.01f, facing);
                sr.transform.rotation = Quaternion.identity;
                sr.color = Color.white;
                float end = 0.28f * burstScale;
                // v38: burst art origin at left edge, flames extend
                // right; flip so origin sits on shield face and
                // flames rebound toward attacker (was unflipped:
                // diffusion ran through shield / gap at face).
                Vector3 s0 = new Vector3(-facing * end * 0.45f, end * 0.45f, 1f);
                Vector3 s1 = new Vector3(-facing * end, end, 1f);
                sr.transform.localScale = s0;
                _activeFx.Add(new TransientFx
                {
                    tf = sr.transform, sr = sr, duration = 0.32f,
                    startScale = s0, endScale = s1, baseColor = Color.white,
                    easeOutQuad = true, flipbookFrames = impactBurstSeq
                });
            }
        }

        // v33-sample: Luo charge-up aura. Layered amber flame columns
        // framing the hero (empty center, renders behind hero so it
        // never covers body/hands) over a cracked glowing ground ring.
        // Called on the charge FX tick; grows/brighter with ratio.
        public void SpawnLuoChargeAura(Vector3 pos, float ratio)
        {
            if (luoChargeAuraSprite == null) return;
            var sr = RentFxRenderer("Fx_LuoChargeAura", luoChargeAuraSprite,
                additive: false, SortingOrder.CombatVfx - 2);
            float h = Mathf.Lerp(1.9f, 2.9f, ratio);
            float w = h * (512f / 768f) * Mathf.Lerp(0.85f, 1.10f, ratio);
            sr.transform.position = pos + Vector3.up * (h * 0.5f - 0.06f);
            sr.transform.rotation = Quaternion.identity;
            Color c = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 0.95f, ratio));
            sr.color = c;
            Vector3 s0 = new Vector3(w / 5.12f, h / 7.68f, 1f);
            Vector3 s1 = s0 * 1.12f;
            sr.transform.localScale = s0;
            _activeFx.Add(new TransientFx
            {
                tf = sr.transform,
                sr = sr,
                duration = 0.24f,
                startScale = s0,
                endScale = s1,
                baseColor = c,
                easeOutQuad = true
            });
        }

        public void SpawnLuoSkillQuake(Vector3 groundPos, float scale = 1.65f)
        {
            // v31: radial ground wave still hits everyone in radius
            // (that is the skill), but it must visibly break on each
            // enemy body: contact sparks + rock debris at every enemy
            // inside the blast, none on a whiff.
            float blastR = scale > 2f ? 5.6f : 4.9f;
            foreach (var e in EnemyActor2D.ActiveEnemies)
            {
                if (e == null || e.IsDead || e.IsPacifiedNpc) continue;
                Vector3 ep = e.transform.position;
                if (Mathf.Abs(ep.x - groundPos.x) > blastR) continue;
                if (Mathf.Abs(ep.y - groundPos.y) > 1.60f) continue;
                int outDir = ep.x >= groundPos.x ? 1 : -1;
                EmitDirectionalSparks(ep + new Vector3(-outDir * 0.48f, 0.55f, 0f),
                    outDir, new Color(1f, 0.74f, 0.24f, 1f), 8);
                EmitRockDebris(ep + Vector3.up * 0.10f, 5);
            }
            // v32: Lilia failed v31 quake - blast sprite too big
            // (5.55u wide / 2.51u tall normal, sunk below the floor,
            // covering bodies) and its red-orange clashed with Zhuo's
            // scarlet. Sprite recolored amber-earth (hue +20deg) and
            // shrunk/flattened to hug the ground; crater/ring pulled
            // in with it. Hit radius/damage unchanged.
            SpawnGroundCrater(groundPos, scale * 0.95f);
            SpawnShockwaveRing(groundPos + Vector3.up * 0.14f, new Color(1f, 0.72f, 0.18f, 0.85f), scale * 1.85f, 0.34f, flatGround: true);
            EmitDustPuff(groundPos + Vector3.up * 0.10f, 10, new Color(0.76f, 0.66f, 0.52f, 0.68f));
            EmitFlameEmbers(groundPos + Vector3.up * 0.38f, new Color(1f, 0.62f, 0.18f, 0.96f), 22);
            EmitRockDebris(groundPos + Vector3.up * 0.18f, 22);
            AddTrauma(0.45f);

            if (hitRingSharpSprite != null)
            {
                var ringSr = RentFxRenderer("Fx_QuakeSharpRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 2, matOverride: energyScrollVfxMaterial);
                ringSr.transform.position = groundPos + Vector3.up * 0.22f;
                ringSr.transform.rotation = Quaternion.identity;
                Color rc = new Color(1f, 0.78f, 0.26f, 0.55f);
                ringSr.color = rc;
                Vector3 rs0 = new Vector3(scale * 0.18f, scale * 0.10f, 1f);
                Vector3 rs1 = new Vector3(scale * 0.70f, scale * 0.28f, 1f);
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
            // v32: 768x384 sprite at 100PPU. End size normal =
            // 3.96u wide x 1.32u tall (was 5.55 x 2.51), charged =
            // 5.18 x 1.73 (was 7.26 x 3.29); center lifted so the
            // flattened blast sits on the ground instead of sinking
            // a full body-height below it.
            sr.transform.position = groundPos + Vector3.up * 0.62f;
            sr.transform.rotation = Quaternion.identity;
            sr.color = Color.white;

            Vector3 s0 = new Vector3(scale * 0.20f, scale * 0.16f, 1f);
            Vector3 s1 = new Vector3(scale * 0.34f, scale * 0.30f, 1f);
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


        public void SpawnZhuoBlinkSlash(Vector3 startPos, Vector3 endPos, SpriteRenderer zhuoSr, float aoeRadius)
        {
            Vector3 a = startPos + Vector3.up * 0.92f;
            Vector3 b = endPos + Vector3.up * 0.92f;
            Vector3 delta = b - a;
            float dist = Mathf.Max(0.8f, delta.magnitude);
            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            // 1. v21 ink dash: wide torn deep-crimson brush ribbon smeared
            // along the blink path (all-new art; replaces the old beam).
            // Non-additive, behind characters, dissipates in 4 frames.
            if (zhuoInkDashSprite != null)
            {
                var dashSr = RentFxRenderer("Fx_ZhuoInkDash", zhuoInkDashSprite,
                    additive: false, SortingOrder.CombatVfx + 1);
                dashSr.transform.position = (a + b) * 0.5f;
                dashSr.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                Color bc = new Color(0.90f, 0.84f, 0.86f, 0.72f);
                dashSr.color = bc;
                // dash sprite is 512x256 at 100 PPU: stretch x to path length,
                // keep a broad but not body-covering ribbon height.
                float lenScale = dist / 5.12f;
                Vector3 bs0 = new Vector3(lenScale, 0.42f, 1f);
                Vector3 bs1 = new Vector3(lenScale * 1.03f, 0.32f, 1f);
                dashSr.transform.localScale = bs0;
                _activeFx.Add(new TransientFx
                {
                    tf = dashSr.transform,
                    sr = dashSr,
                    duration = 0.30f,
                    startScale = bs0,
                    endScale = bs1,
                    baseColor = bc,
                    easeOutQuad = true,
                    flipbookFrames = zhuoInkDashSeq,
                    flipbookWeights = zhuoInkDashSeq != null && zhuoInkDashSeq.Length == 4
                        ? new[] { 0.30f, 0.30f, 0.24f, 0.16f } : null,
                    alphaHoldUntil = 0.55f
                });
            }

            // 2. Three fading deep-crimson afterimages along blink trajectory
            if (zhuoSr != null)
            {
                float[] us = { 0.0f, 0.35f, 0.70f };
                for (int i = 0; i < us.Length; i++)
                {
                    Vector3 ghostPos = Vector3.Lerp(startPos, endPos, us[i]);
                    float alpha = Mathf.Lerp(0.34f, 0.58f, us[i]);
                    SpawnAfterimageAt(zhuoSr, ghostPos, new Color(0.62f, 0.12f, 0.14f, alpha), 0.24f + i * 0.05f);
                }
            }

            // 3. v29 cross slash at landing: both strokes back to the
            // aligned sizes (stroke1 peak width 1.45u scale 0.309,
            // stroke2 1.30u scale 0.277 with a 30% thinner band via
            // scaleY 0.194, starting 70ms later), tilted so the two
            // bands cross as an X in front of the shield. v30: v29
            // strokes stopped short of the shield (sparks floated);
            // both moved forward (spawn 0.94/0.83, centers split
            // vertically so the X stays readable on a whiff) and tilt steepened
            // to -39/+39deg so each band front reaches the shield
            // face, is truncated there, and fires contact sparks at
            // the truncation point on its peak frame.
            {
                int dir = delta.x >= 0f ? 1 : -1;
                SpawnInkArcSeq(zhuoArcUpSprite, zhuoArcUpSeq,
                    endPos + new Vector3(dir * 0.94f, 1.37f, 0f), dir, 0.309f,
                    startTiltDeg: -23f, endTiltDeg: -39f, scaleY: -0.309f, facing: dir,
                    tint: new Color(1.18f, 1.06f, 1.06f, 0.98f),
                    drift: new Vector2(dir * 0.35f, -0.28f), clipOrigin: endPos,
                    contactSparkYOffset: -0.16f);
                SpawnInkArcSeq(zhuoArcUpSprite, zhuoArcUpSeq,
                    endPos + new Vector3(dir * 0.83f, 0.78f, 0f), dir, 0.277f,
                    startTiltDeg: 23f, endTiltDeg: 39f,
                    delay: 0.07f, duration: 0.24f, scaleY: 0.194f,
                    tint: new Color(1.25f, 1.05f, 1.05f, 0.98f), facing: dir,
                    drift: new Vector2(dir * 0.30f, 0.22f), clipOrigin: endPos,
                    contactSparkYOffset: 0.06f);
            }

            SpawnHitImpact(b, delta.x >= 0f ? 1 : -1, new Color(0.72f, 0.16f, 0.18f, 1f), isHeavy: true, isCrit: true);
            if (hitRingSharpSprite != null)
            {
                var lrSr = RentFxRenderer("Fx_ZhuoLandingRing", hitRingSharpSprite, additive: true, SortingOrder.CombatVfx + 1);
                lrSr.transform.position = endPos + Vector3.up * 0.16f;
                lrSr.transform.rotation = Quaternion.identity;
                Color lc = new Color(0.72f, 0.18f, 0.20f, 0.85f);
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
            EmitDirectionalSparks(b, delta.x >= 0f ? 1 : -1, new Color(0.80f, 0.24f, 0.24f, 1f), 14);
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
                if (fx.elapsed < 0f)
                {
                    fx.sr.enabled = false;
                    _activeFx[i] = fx;
                    continue;
                }
                fx.sr.enabled = true;
                float t = Mathf.Clamp01(fx.elapsed / Mathf.Max(0.01f, fx.duration));
                float et = fx.easeOutQuad ? (1f - (1f - t) * (1f - t)) : t;

                // v30: contact sparks at the arc truncation point,
                // fired once when the band reaches its peak frame.
                if (fx.contactSparkAt > 0f && !fx.contactSparkFired && t >= fx.contactSparkAt)
                {
                    fx.contactSparkFired = true;
                    EmitDirectionalSparks(fx.contactSparkPos, fx.contactSparkDir,
                        fx.contactSparkColor.a > 0f ? fx.contactSparkColor
                            : new Color(1f, 0.72f, 0.28f, 1f),
                        fx.contactSparkCount > 0 ? fx.contactSparkCount : 8);
                    // v34: weapon collision must explode/diffuse,
                    // not just spark: expanding ring + rock debris
                    // + embers + dust radiate from the contact
                    // point. Whiff never sets contactSparkAt, so
                    // no burst on a miss.
                    if (fx.contactBurstScale > 0f)
                    {
                        SpawnLuoContactBurst(fx.contactSparkPos,
                            fx.contactBurstScale, -fx.contactSparkDir);
                        EmitRockDebris(fx.contactSparkPos, 18, fx.contactSparkDir);
                        EmitFlameEmbers(fx.contactSparkPos,
                            new Color(1f, 0.62f, 0.18f, 0.96f), 16, fx.contactSparkDir);
                        EmitDustPuff(fx.contactSparkPos, 12,
                            new Color(0.76f, 0.66f, 0.52f, 0.60f), fx.contactSparkDir);
                    }
                }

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
                    else if (fx.flipbookLoopFps > 0f)
                    {
                        fi = Mathf.FloorToInt(fx.elapsed * fx.flipbookLoopFps) % fx.flipbookFrames.Length;
                    }
                    else
                    {
                        fi = Mathf.Clamp(Mathf.FloorToInt(t * fx.flipbookFrames.Length), 0, fx.flipbookFrames.Length - 1);
                    }
                    if (fx.flipbookFrames[fi] != null)
                        fx.sr.sprite = fx.flipbookFrames[fi];
                }

                if (fx.hasDrift)
                    fx.tf.position = Vector3.Lerp(fx.startPos, fx.endPos, et);
                fx.tf.localScale = Vector3.Lerp(fx.startScale, fx.endScale,
                    fx.growByPeak ? Mathf.Min(1f, et / 0.75f) : et);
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
