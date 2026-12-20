using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Centralizes hitstop, bullet-time slow motion, camera shake, slash crescents,
    /// shockwave rings, and pooled blood droplets/puddles (strictly capped per spec).
    /// </summary>
    public sealed class GameFeelDirector : MonoBehaviour
    {
        public static GameFeelDirector Instance { get; private set; }

        public Sprite circleSprite;
        public Sprite ringSprite;
        public Sprite slashSprite;

        public bool IsPaused { get; private set; }
        public float ShakeOffsetX { get; private set; }
        public float ShakeOffsetY { get; private set; }

        private float _hitstopRemaining;
        private float _bulletTimeRemaining;
        private float _guidedSlowMoRemaining;
        private float _shakeAmplitude;
        private float _shakeRemaining;

        private readonly Queue<GameObject> _puddleQueue = new Queue<GameObject>();
        private readonly List<TransientFx> _activeFx = new List<TransientFx>();

        // Pooled 2D ParticleSystem emitters (per Unity craft-game-floors/references/vfx.md)
        private ParticleSystem _hitSparkPs;
        private ParticleSystem _dustPuffPs;
        private ParticleSystem _pickupBurstPs;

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
            public Color baseColor;
        }

        private void Awake()
        {
            Instance = this;
            InitializePooledParticles();
        }

        private ParticleSystem CreatePooledEmitter(string psName, int order, float startSizeMin, float startSizeMax,
            float lifeMin, float lifeMax, float speedMin, float speedMax, float gravityMod, int maxParticles)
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

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var mat = new Material(sh);
                if (circleSprite != null) mat.mainTexture = circleSprite.texture;
                rend.material = mat;
            }
            rend.sortingOrder = order;
            return ps;
        }

        private void InitializePooledParticles()
        {
            _hitSparkPs = CreatePooledEmitter("Ps_HitSparks", SortingOrder.CombatVfx + 2, 0.09f, 0.18f, 0.18f, 0.30f, 4.2f, 8.2f, 0.8f, 160);
            _dustPuffPs = CreatePooledEmitter("Ps_DustPuffs", SortingOrder.GroundDecals + 4, 0.14f, 0.26f, 0.24f, 0.38f, 0.9f, 2.2f, -0.15f, 80);
            _pickupBurstPs = CreatePooledEmitter("Ps_PickupBurst", SortingOrder.CombatVfx + 3, 0.10f, 0.19f, 0.30f, 0.55f, 2.2f, 4.4f, 0.45f, 90);
        }

        public void EmitHitSparks(Vector3 pos, Color color, int count = 10)
        {
            if (_hitSparkPs == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                startColor = color,
                applyShapeToPosition = true
            };
            _hitSparkPs.Emit(ep, Mathf.Clamp(count, 4, 24));
        }

        public void EmitDustPuff(Vector3 pos, int count = 5)
        {
            if (_dustPuffPs == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + Vector3.up * 0.06f,
                startColor = new Color(0.76f, 0.66f, 0.54f, 0.65f),
                applyShapeToPosition = true
            };
            _dustPuffPs.Emit(ep, Mathf.Clamp(count, 3, 12));
        }

        public void EmitPickupBurst(Vector3 pos, Color color, int count = 12)
        {
            if (_pickupBurstPs == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                startColor = color,
                applyShapeToPosition = true
            };
            _pickupBurstPs.Emit(ep, Mathf.Clamp(count, 6, 20));
        }

        public void SetMenuPause(bool paused)
        {
            IsPaused = paused;
            ApplyTimeScale();
        }

        public void TriggerHitstop(float seconds)
        {
            _hitstopRemaining = Mathf.Max(_hitstopRemaining, seconds);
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
            _shakeAmplitude = Mathf.Max(_shakeAmplitude, amplitude);
            _shakeRemaining = Mathf.Max(_shakeRemaining, duration);
        }

        private void ApplyTimeScale()
        {
            if (IsPaused)
            {
                Time.timeScale = 0f;
                return;
            }
            if (_hitstopRemaining > 0f)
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
            float unscaled = Time.unscaledDeltaTime;
            if (!IsPaused)
            {
                bool changed = false;
                if (_hitstopRemaining > 0f)
                {
                    _hitstopRemaining -= unscaled;
                    if (_hitstopRemaining <= 0f) changed = true;
                }
                else if (_guidedSlowMoRemaining > 0f)
                {
                    _guidedSlowMoRemaining -= unscaled;
                    if (_guidedSlowMoRemaining <= 0f) changed = true;
                }
                else if (_bulletTimeRemaining > 0f)
                {
                    _bulletTimeRemaining -= unscaled;
                    if (_bulletTimeRemaining <= 0f) changed = true;
                }
                if (changed) ApplyTimeScale();

                if (_shakeRemaining > 0f)
                {
                    _shakeRemaining -= unscaled;
                    float damp = Mathf.Clamp01(_shakeRemaining / 0.2f);
                    ShakeOffsetX = Random.Range(-1f, 1f) * _shakeAmplitude * damp;
                    ShakeOffsetY = Random.Range(-1f, 1f) * _shakeAmplitude * damp;
                }
                else
                {
                    ShakeOffsetX = ShakeOffsetY = 0f;
                    _shakeAmplitude = 0f;
                }
            }

            TickTransientFx(Time.deltaTime);
        }

        public void SpawnSlashArc(Vector3 pos, int facing, Color color, float scale = 1.45f, float tiltDeg = 0f)
        {
            if (slashSprite == null) return;
            var go = new GameObject("Fx_Slash");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, tiltDeg * facing);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = slashSprite;
            sr.sortingOrder = SortingOrder.CombatVfx;
            sr.color = color;

            Vector3 s0 = new Vector3(facing * scale * 0.75f, scale * 0.75f, 1f);
            Vector3 s1 = new Vector3(facing * scale * 1.25f, scale * 1.15f, 1f);
            go.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = go.transform, sr = sr, duration = 0.16f,
                startScale = s0, endScale = s1, baseColor = color
            });
        }

        public void SpawnShockwaveRing(Vector3 pos, Color color, float endScale = 2.6f, float duration = 0.26f, bool flatGround = false)
        {
            if (ringSprite == null) return;
            var go = new GameObject("Fx_Ring");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ringSprite;
            sr.sortingOrder = flatGround ? SortingOrder.GroundDecals + 2 : SortingOrder.CombatVfx;
            color.a *= 0.55f;
            sr.color = color;

            Vector3 s0 = (flatGround ? new Vector3(0.45f, 0.16f, 1f) : new Vector3(0.35f, 0.35f, 1f)) * 0.36f;
            Vector3 s1 = (flatGround ? new Vector3(endScale, endScale * 0.34f, 1f) : new Vector3(endScale * 0.62f, endScale * 0.62f, 1f)) * 0.36f;
            go.transform.localScale = s0;

            _activeFx.Add(new TransientFx
            {
                tf = go.transform, sr = sr, duration = duration,
                startScale = s0, endScale = s1, baseColor = color
            });
        }

        public void SpawnBloodBurst(Vector3 hitPos, int dir, int droplets = 8, float groundY = -2.25f)
        {
            if (circleSprite == null) return;
            Color brickRed = new Color(0.54f, 0.09f, 0.10f, CombatTuning.MaxBloodAlpha);
            int count = Mathf.Clamp(droplets, 6, 12);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Fx_BloodDrop");
                go.transform.position = hitPos + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.15f, 0.2f), 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = circleSprite;
                sr.sortingOrder = SortingOrder.CombatVfx - 2;
                sr.color = brickRed;
                float sz = Random.Range(0.08f, 0.16f);
                Vector3 sc = new Vector3(sz, sz, 1f);
                go.transform.localScale = sc;

                Vector2 vel = new Vector2(
                    dir * Random.Range(1.8f, 5.2f) + Random.Range(-0.8f, 0.8f),
                    Random.Range(2.2f, 5.8f));

                _activeFx.Add(new TransientFx
                {
                    tf = go.transform, sr = sr,
                    velocity = vel, gravity = 16f,
                    groundY = groundY + Random.Range(-0.18f, 0.12f),
                    spawnPuddle = i < 2,
                    duration = 0.55f,
                    startScale = sc, endScale = sc * 0.6f,
                    baseColor = brickRed
                });
            }
        }

        private void SpawnGroundPuddle(Vector3 pos)
        {
            if (circleSprite == null) return;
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
                sr.sprite = circleSprite;
                sr.sortingOrder = SortingOrder.GroundDecals;
            }

            go.transform.SetParent(transform, true);
            go.transform.position = pos;
            float w = Random.Range(0.32f, 0.62f);
            go.transform.localScale = new Vector3(w, w * 0.28f, 1f);
            var rend = go.GetComponent<SpriteRenderer>();
            rend.color = new Color(0.42f, 0.07f, 0.08f, Random.Range(0.48f, CombatTuning.MaxBloodAlpha));
            _puddleQueue.Enqueue(go);
        }

        private void TickTransientFx(float dt)
        {
            for (int i = _activeFx.Count - 1; i >= 0; i--)
            {
                var fx = _activeFx[i];
                if (fx.tf == null)
                {
                    _activeFx.RemoveAt(i);
                    continue;
                }

                fx.elapsed += dt;
                float t = Mathf.Clamp01(fx.elapsed / Mathf.Max(0.01f, fx.duration));

                if (fx.gravity > 0f)
                {
                    fx.velocity.y -= fx.gravity * dt;
                    fx.tf.position += (Vector3)(fx.velocity * dt);
                    if (fx.tf.position.y <= fx.groundY)
                    {
                        if (fx.spawnPuddle)
                            SpawnGroundPuddle(new Vector3(fx.tf.position.x, fx.groundY, 0f));
                        Destroy(fx.tf.gameObject);
                        _activeFx.RemoveAt(i);
                        continue;
                    }
                }

                fx.tf.localScale = Vector3.Lerp(fx.startScale, fx.endScale, t);
                Color c = fx.baseColor;
                c.a = fx.baseColor.a * (1f - t * t);
                fx.sr.color = c;

                if (fx.elapsed >= fx.duration)
                {
                    Destroy(fx.tf.gameObject);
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
