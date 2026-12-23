using System;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Game-feel timing only: pause, hit-stop, slow-mo and trauma camera
    /// shake. All visual effects were removed (v46, user order); this
    /// class spawns nothing.
    /// </summary>
    public sealed class GameFeelDirector : MonoBehaviour
    {
        public static GameFeelDirector Instance { get; private set; }

        // Base time scale (1 in game). Hit-stop / slow-mo durations
        // scale with it instead of snapping back to 1x.
        public static float TimeScaleBase = 1f;

        public bool IsPaused { get; private set; }
        public bool IsTutorialModalPaused { get; private set; }
        public float ShakeOffsetX { get; private set; }
        public float ShakeOffsetY { get; private set; }

        private double _hitstopUntilRealtime;
        private float _bulletTimeRemaining;
        private float _guidedSlowMoRemaining;
        private float _trauma;
        private float _shakeClock;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            _hitstopUntilRealtime = 0;
            _bulletTimeRemaining = 0f;
            _guidedSlowMoRemaining = 0f;
            _trauma = 0f;
            ShakeOffsetX = ShakeOffsetY = 0f;
            IsTutorialModalPaused = false;
            if (!IsPaused) Time.timeScale = TimeScaleBase;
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

        // ---- Normal-attack hit feedback tiers ----
        // One entry per landed normal hit: hit-stop + trauma + pitch.
        private readonly struct HitFeedbackProfile
        {
            public readonly float Hitstop, Trauma, PitchOffset;
            public HitFeedbackProfile(float h, float t, float pitch)
            { Hitstop = h; Trauma = t; PitchOffset = pitch; }
        }

        private static HitFeedbackProfile NormalHitProfile(CharacterFormId form, bool finisher) => form switch
        {
            // Luo hammer: heaviest. Zhuo: light/fast. Xia wind: pushy mid.
            // Xia classic fists: short and dry.
            CharacterFormId.LuoClassic => finisher ? new HitFeedbackProfile(0.060f, 0.50f, -0.10f)
                                                    : new HitFeedbackProfile(0.055f, 0.45f, -0.08f),
            CharacterFormId.ZhuoNinja => finisher ? new HitFeedbackProfile(0.045f, 0.35f, 0.10f)
                                                  : new HitFeedbackProfile(0.040f, 0.30f, 0.08f),
            CharacterFormId.XiaWind => finisher ? new HitFeedbackProfile(0.050f, 0.40f, 0.04f)
                                                : new HitFeedbackProfile(0.045f, 0.35f, 0.02f),
            CharacterFormId.XiaClassic => finisher ? new HitFeedbackProfile(0.045f, 0.38f, -0.04f)
                                                   : new HitFeedbackProfile(0.040f, 0.32f, -0.02f),
            _ => new HitFeedbackProfile(0.045f, 0.35f, 0f),
        };

        /// <summary>Fire the hit-stop + trauma bundle once per landed normal hit.</summary>
        public void PlayNormalHitFeedback(CharacterFormId form, bool finisher)
        {
            var p = NormalHitProfile(form, finisher);
            TriggerHitstop(p.Hitstop);   // realtime deadline: overlaps extend, never cut short
            _trauma = Mathf.Max(_trauma, p.Trauma); // cap at profile: multi-projectile hits don't stack
        }

        public static float NormalHitPitchOffset(CharacterFormId form, bool finisher)
            => NormalHitProfile(form, finisher).PitchOffset;

        public void TriggerHitstop(float seconds)
        {
            if (seconds <= 0f) return;
            _hitstopUntilRealtime = Math.Max(_hitstopUntilRealtime,
                Time.realtimeSinceStartupAsDouble + seconds / Mathf.Max(0.01f, TimeScaleBase));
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
                Time.timeScale = 0.03f * TimeScaleBase;
                return;
            }
            if (_guidedSlowMoRemaining > 0f)
            {
                Time.timeScale = 0.18f * TimeScaleBase;
                return;
            }
            if (_bulletTimeRemaining > 0f)
            {
                Time.timeScale = CombatTuning.RedBulletTimeScale * TimeScaleBase;
                return;
            }
            Time.timeScale = TimeScaleBase;
        }

        private void Update()
        {
            float unscaled = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (IsPaused || IsTutorialModalPaused) return;

            bool changed = false;
            if (_hitstopUntilRealtime > 0 && Time.realtimeSinceStartupAsDouble >= _hitstopUntilRealtime)
            {
                _hitstopUntilRealtime = 0;
                changed = true;
            }
            else if (_hitstopUntilRealtime <= 0 && _guidedSlowMoRemaining > 0f)
            {
                _guidedSlowMoRemaining -= unscaled * TimeScaleBase;
                if (_guidedSlowMoRemaining <= 0f) changed = true;
            }
            else if (_hitstopUntilRealtime <= 0 && _bulletTimeRemaining > 0f)
            {
                _bulletTimeRemaining -= unscaled * TimeScaleBase;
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
    }
}
