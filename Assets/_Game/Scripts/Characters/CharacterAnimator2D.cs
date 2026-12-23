using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// V29 True Multi-Frame Zero-Reuse 2D Character Animator:
    /// - Dedicated 6-frame run cycle (never hardcoded to 4!).
    /// - Dedicated 4-frame Jump cycle (takeoff / rise / apex / fall).
    /// - Dedicated 3-frame Dodge dash cycle (coil / lunge / brake).
    /// - Dedicated 3-hit combo attack clips (2 frames per hit = 6 distinct hero attack frames; 4 for enemies).
    /// - Dedicated E-skill clips (3-4 frames) & E-skill Recast clips (3 frames for Zhuo Blink Slash).
    /// - Dedicated 3-frame Hurt reaction clips (flinch / stagger / kneel).
    /// - Supports alternate form sets (XiaWind, GuardBroken, LuoRage) seamlessly.
    /// </summary>
    public sealed class CharacterAnimator2D : MonoBehaviour
    {
        [Header("Core / Legacy Pose Set")]
        public Sprite idleSprite;
        public Sprite[] runFrames;
        public Sprite attackSprite;
        public Sprite attack2Sprite;
        public Sprite hurtSprite;
        public Sprite skillSprite;

        [Header("V29 Dedicated Multi-Frame Action Sets (Zero Reuse)")]
        public Sprite[] idleFrames;
        public Sprite[] jumpFrames;
        public Sprite[] dodgeFrames;
        public Sprite[] attack1Frames;
        public Sprite[] attack2Frames;
        public Sprite[] attack3Frames;
        public Sprite[] skillFrames;
        public Sprite[] skillRecastFrames;
        public Sprite skillChargeSprite; // Ailisi: Luo hold-to-charge pose
        public bool combo3UsesSkillFrames;
        public Sprite[] hurtFrames;

        [Header("Armed Body 8-Frame Pose Set (far arm hidden for Modular Weapon-Arm Rig)")]
        public Sprite armedIdleSprite;
        public Sprite[] armedRunFrames;
        public Sprite armedAttackSprite;
        public Sprite armedAttack2Sprite;
        public Sprite armedHurtSprite;

        [Header("Alternate Form Pose Set (XiaWind / GuardBroken / LuoRage)")]
        public Sprite altIdleSprite;
        public Sprite[] altIdleFrames;
        public Sprite[] altRunFrames;
        public Sprite altAttackSprite;
        public Sprite altAttack2Sprite;
        public Sprite altHurtSprite;
        public Sprite[] altJumpFrames;
        public Sprite[] altDodgeFrames;
        public Sprite[] altAttack1Frames;
        public Sprite[] altAttack2Frames;
        public Sprite[] altAttack3Frames;
        public Sprite[] altSkillFrames;
        public Sprite[] altSkillRecastFrames;
        public Sprite[] altHurtFrames;

        [Header("Finger-Over-Handle Overlays")]
        public Sprite idleFingerSprite;
        public Sprite[] runFingerSprites;
        public Sprite attackFingerSprite;
        public Sprite attack2FingerSprite;
        public Sprite hurtFingerSprite;

        [Header("Exact Per-Frame Hand Grip Coordinates")]
        public Vector2 idleGrip = new Vector2(0.35f, 1.35f);
        public Vector2[] runGrips = new Vector2[4];
        public Vector2 attackGrip = new Vector2(0.85f, 1.42f);
        public Vector2 attack2Grip = new Vector2(0.75f, 1.25f);
        public Vector2 hurtGrip = new Vector2(0.30f, 1.35f);

        [Header("Per-Frame Far-Shoulder Anchors (Modular Weapon-Arm Rig)")]
        public Vector2 idleShoulder = new Vector2(0.27f, 1.82f);
        public Vector2[] runShoulders = new Vector2[4];
        public Vector2 attackShoulder = new Vector2(0.33f, 1.75f);
        public Vector2 attack2Shoulder = new Vector2(0.32f, 1.61f);
        public Vector2 hurtShoulder = new Vector2(0.26f, 1.62f);
        public Vector2 armHandLocalOffset = new Vector2(0.75f, -0.07f);

        [Header("Renderers")]
        public Transform visualRoot;
        public SpriteRenderer bodyRenderer;
        public SpriteRenderer fingerOverlayRenderer;
        public Transform weaponArmPivot;
        public SpriteRenderer weaponArmRenderer;
        public SpriteRenderer weaponArmFingersRenderer;
        public Transform weaponPivot;
        public SpriteRenderer weaponRenderer;
        public Transform shoulderCannonPivot;
        public SpriteRenderer shoulderCannonRenderer;
        public Transform shadowTransform;

        public int Facing { get; private set; } = 1;
        public PoseState CurrentPose { get; private set; } = PoseState.Idle;
        public bool IsAlternateFormActive { get; private set; }
        public float CurrentAltitude { get; private set; }
        public float ActiveArmRestDeg { get; private set; }
        public float ActiveWristRestDeg { get; private set; }
        public bool IsUsingModularArm =>
            !IsAlternateFormActive && weaponArmPivot != null && weaponArmRenderer != null && _assignedWeaponSprite != null;

        [Header("Locomotion Stride Style")]
        public bool scaleBoostOnAlternateForm = false;
        public float strideRateMultiplier = 1.65f;
        public float strideBobHeight = 0.03f;
        public float runForwardLeanDeg = 1.5f;

        private Sprite _assignedWeaponSprite;
        private HeroId _heroId = HeroId.Luo;
        private WeaponId _weaponId = WeaponId.None;
        private AttackMotionStyle _activeStyle = AttackMotionStyle.HorizontalStrike;
        private Vector2 _weaponGripOffset;
        private float _assignedWeaponScale = 0.44f;
        private float _armRestAngle;
        private float _restWeaponAngle = 28f;
        private float _stridePhase;
        private float _poseLockTimer;
        private float _flashTimer;
        private float _swingTimer = -1f;
        private float _swingDuration = 0.22f;
        private float _swingStartDeg;
        private float _swingEndDeg;
        private float _anticipationTimer;
        private float _anticipationDuration = 0.10f;
        private float _landingSquashTimer;
        private float _landingSquashDuration = 0.10f;
        private float _cannonRecoilTimer;
        private Vector3 _baseScale = Vector3.one;
        private float _groundY;
        private Vector2 _currentActiveGrip;
        private Vector2 _currentActiveShoulder;

        // V29 Clip Sequencer for multi-frame attacks, skills, skill recasts, and hurts
        private Sprite[] _activeClip;
        private float[] _activeClipSplits;
        private float _clipElapsed;
        private float _clipDuration;

        // v44 Luo hammer presentation: per-frame scale normalizes the
        // hand-drawn hammer-head size across the swing (heads were
        // drawn 70-120px depending on frame), a short ghost of the
        // previous pose bridges frame changes (no hammer teleport),
        // and a shield-brace pose replaces the hurt clip for a guard
        // whose riot shield is still up (shield never flips away).
        private float _frameScale = 1f;
        private float _ghostTimer;
        private float _braceTimer;
        private float _braceDuration;

        private static float LuoFrameScale(Sprite spr)
        {
            if (spr == null) return 1f;
            switch (spr.name)
            {
                case "luohammer_atk1_0": return 1.04f;
                case "luohammer_atk1_mid_a": return 0.94f;
                case "luohammer_atk1_mid_b": return 1.03f;
                case "luohammer_atk1_1": return 1.10f;
                case "luohammer_atk2_0": return 1.05f;
                case "luohammer_atk2_mid_a": return 1.06f;
                case "luohammer_atk2_mid": return 0.96f;
                case "luohammer_atk2_mid_b": return 0.98f;
                case "luohammer_atk2_1": return 0.97f;
                case "luohammer_atk3_0": return 1.06f;
                case "luohammer_atk3_mid_a": return 0.99f;
                case "luohammer_atk3_mid": return 1.02f;
                case "luohammer_atk3_mid_b": return 0.99f;
                case "luohammer_atk3_1": return 1.02f;
                default: return 1f;
            }
        }

        private static bool IsLuoAttackFrame(Sprite spr)
            => spr != null && spr.name.StartsWith("luohammer_atk");

        private void Awake()
        {
            if (visualRoot != null)
                _baseScale = new Vector3(Mathf.Abs(visualRoot.localScale.x), visualRoot.localScale.y, 1f);
            _groundY = transform.position.y;
            _currentActiveGrip = idleGrip;
            _currentActiveShoulder = idleShoulder;
        }

        public void SetGroundReferenceY(float groundY) => _groundY = groundY;
        public void SetAltitude(float altitude) => CurrentAltitude = Mathf.Max(0f, altitude);

        public void UpdateDepthSorting(float groundY, bool isGhost = false)
        {
            int baseOrder = 20 + Mathf.Clamp(Mathf.RoundToInt((-groundY - 2.6f) * 20f), 0, 56) * 4;
            if (isGhost) baseOrder = Mathf.Max(12, baseOrder - 2);
            if (bodyRenderer != null) bodyRenderer.sortingOrder = baseOrder;
            if (weaponArmRenderer != null) weaponArmRenderer.sortingOrder = baseOrder - 3;
            if (weaponRenderer != null) weaponRenderer.sortingOrder = baseOrder - 2;
            if (weaponArmFingersRenderer != null) weaponArmFingersRenderer.sortingOrder = baseOrder - 1;
            if (fingerOverlayRenderer != null) fingerOverlayRenderer.sortingOrder = baseOrder + 2;
            if (shoulderCannonRenderer != null) shoulderCannonRenderer.sortingOrder = baseOrder + 1;
        }

        public void SetFacing(int dir)
        {
            Facing = dir >= 0 ? 1 : -1;
            if (visualRoot != null)
            {
                Vector3 s = visualRoot.localScale;
                s.x = Mathf.Abs(_baseScale.x) * Facing;
                visualRoot.localScale = s;
            }
        }

        public void SetAlternateForm(bool active)
        {
            if (IsAlternateFormActive == active) return;
            IsAlternateFormActive = active;
            _activeClip = null;
            RefreshWeaponVisibility();
            _poseLockTimer = 0f;
            ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, idleShoulder, force: true);
        }

        public void SetShoulderCannonActive(bool active)
        {
            if (shoulderCannonRenderer != null)
                shoulderCannonRenderer.enabled = active;
        }

        public void TriggerShoulderCannonRecoil() => _cannonRecoilTimer = 0.14f;

        public void SetWeaponSprite(Sprite sprite, float scale = 0.44f, float restAngleDeg = 28f)
            => SetWeaponContext(_heroId, _weaponId, sprite, scale, 0f, restAngleDeg, Vector2.zero);

        public void SetWeaponContext(HeroId hero, WeaponId weapon, Sprite sprite, float scale, float restAngleDeg, Vector2 gripOffset)
            => SetWeaponContext(hero, weapon, sprite, scale, 0f, restAngleDeg, gripOffset);

        public void SetWeaponContext(HeroId hero, WeaponId weapon, Sprite sprite, float scale, float armRestDeg, float wristRestDeg, Vector2 gripOffset)
        {
            _heroId = hero;
            _weaponId = weapon;
            _assignedWeaponSprite = sprite;
            _assignedWeaponScale = scale;
            _armRestAngle = armRestDeg;
            _restWeaponAngle = wristRestDeg;
            ActiveArmRestDeg = armRestDeg;
            ActiveWristRestDeg = wristRestDeg;
            _weaponGripOffset = gripOffset;
            RefreshWeaponVisibility();
            ApplyFrameForPose(CurrentPose, force: true);
        }

        private void RefreshWeaponVisibility()
        {
            bool showWeapon = !IsAlternateFormActive && _assignedWeaponSprite != null;
            bool useModular = showWeapon && weaponArmPivot != null && weaponArmRenderer != null;

            if (weaponArmRenderer != null) weaponArmRenderer.enabled = useModular;
            if (weaponArmFingersRenderer != null) weaponArmFingersRenderer.enabled = useModular && weaponArmFingersRenderer.sprite != null;
            if (weaponRenderer != null)
            {
                weaponRenderer.sprite = showWeapon ? _assignedWeaponSprite : null;
                weaponRenderer.enabled = showWeapon;
            }
            if (fingerOverlayRenderer != null)
                fingerOverlayRenderer.enabled = showWeapon && !useModular && fingerOverlayRenderer.sprite != null;
            if (weaponPivot != null)
                weaponPivot.localScale = Vector3.one * _assignedWeaponScale;
            if (useModular)
            {
                weaponArmPivot.localPosition = _currentActiveShoulder;
                weaponArmPivot.localRotation = Quaternion.Euler(0f, 0f, _armRestAngle);
                weaponPivot.localPosition = armHandLocalOffset + _weaponGripOffset;
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, _restWeaponAngle);
            }
        }

        private static bool HasFrames(Sprite[] arr) => arr != null && arr.Length > 0 && arr[0] != null;

        private Sprite ActiveIdle =>
            (IsAlternateFormActive && altIdleSprite != null) ? altIdleSprite
            : (IsUsingModularArm && armedIdleSprite != null) ? armedIdleSprite
            : idleSprite;

        private Sprite[] ActiveIdleFrames =>
            (IsAlternateFormActive && HasFrames(altIdleFrames)) ? altIdleFrames : idleFrames;

        private Sprite CurrentIdleFrame()
        {
            // Single original idle frame only. The generated 2nd breathing frame
            // mismatched in color/pose and had white cutout fringe, and two frames
            // can never look continuous. Breathing is procedural (see Idle pose).
            return ActiveIdle;
        }

        private Sprite[] ActiveRunFrames =>
            (IsAlternateFormActive && HasFrames(altRunFrames)) ? altRunFrames
            : (IsUsingModularArm && HasFrames(armedRunFrames)) ? armedRunFrames
            : runFrames;

        private Sprite[] ActiveJumpFrames =>
            (IsAlternateFormActive && HasFrames(altJumpFrames)) ? altJumpFrames : jumpFrames;

        private Sprite[] ActiveDodgeFrames =>
            (IsAlternateFormActive && HasFrames(altDodgeFrames)) ? altDodgeFrames : dodgeFrames;

        private Sprite[] ActiveAttackFramesForCombo(int comboIdx)
        {
            int idx = Mathf.Abs(comboIdx) % 3;
            Sprite[] arr = null;
            if (IsAlternateFormActive)
            {
                arr = idx == 0 ? altAttack1Frames : (idx == 1 ? altAttack2Frames : altAttack3Frames);
                if (!HasFrames(arr) && idx == 2) arr = altAttack2Frames;
            }
            if (!HasFrames(arr))
            {
                arr = idx == 0 ? attack1Frames : (idx == 1 ? attack2Frames
                    : (combo3UsesSkillFrames && HasFrames(skillFrames) ? skillFrames : attack3Frames));
                if (!HasFrames(arr) && idx == 2) arr = attack2Frames;
            }
            return HasFrames(arr) ? arr : null;
        }

        private Sprite[] ActiveSkillFrames(bool isRecast)
        {
            if (isRecast)
            {
                if (IsAlternateFormActive && HasFrames(altSkillRecastFrames)) return altSkillRecastFrames;
                if (HasFrames(skillRecastFrames)) return skillRecastFrames;
            }
            if (IsAlternateFormActive && HasFrames(altSkillFrames)) return altSkillFrames;
            if (HasFrames(skillFrames)) return skillFrames;
            return null;
        }

        private Sprite[] ActiveHurtFrames =>
            (IsAlternateFormActive && HasFrames(altHurtFrames)) ? altHurtFrames : hurtFrames;

        private Sprite ActiveAttack =>
            (IsAlternateFormActive && altAttackSprite != null) ? altAttackSprite
            : (IsUsingModularArm && armedAttackSprite != null) ? armedAttackSprite
            : (attackSprite != null ? attackSprite : idleSprite);

        private Sprite ActiveAttack2 =>
            (IsAlternateFormActive && altAttack2Sprite != null) ? altAttack2Sprite
            : (IsUsingModularArm && armedAttack2Sprite != null) ? armedAttack2Sprite
            : (attack2Sprite != null ? attack2Sprite : ActiveAttack);

        private Sprite ActiveHurt =>
            (IsAlternateFormActive && altHurtSprite != null) ? altHurtSprite
            : (IsUsingModularArm && armedHurtSprite != null) ? armedHurtSprite
            : (hurtSprite != null ? hurtSprite : idleSprite);

        private Sprite ActiveRun(int i)
        {
            Sprite[] arr = ActiveRunFrames;
            if (HasFrames(arr)) return arr[i % arr.Length] ?? ActiveIdle;
            return ActiveIdle;
        }

        private Vector2 ActiveRunShoulder(int i) =>
            (runShoulders != null && runShoulders.Length > 0) ? runShoulders[i % runShoulders.Length] : idleShoulder;

        private Sprite ActiveIdleFinger => IsAlternateFormActive ? null : idleFingerSprite;

        private static PoseState ComboIdxToPose(int comboIdx)
        {
            switch (Mathf.Abs(comboIdx) % 3)
            {
                case 0: return PoseState.AttackA;
                case 1: return PoseState.AttackB;
                default: return PoseState.AttackC;
            }
        }

        private void StartClip(Sprite[] frames, float duration, float[] normalizedSplits = null)
        {
            _activeClip = HasFrames(frames) ? frames : null;
            _activeClipSplits = normalizedSplits;
            _clipElapsed = 0f;
            _clipDuration = Mathf.Max(0.05f, duration);
            if (_activeClip != null)
                ApplyFrame(_activeClip[0], null, attackGrip, attackShoulder, force: true);
        }

        private Sprite EvaluateActiveClip()
        {
            if (_activeClip == null || _activeClip.Length == 0) return null;
            float u = Mathf.Clamp01(_clipElapsed / Mathf.Max(0.01f, _clipDuration));
            if (_activeClipSplits != null && _activeClipSplits.Length == _activeClip.Length - 1)
            {
                for (int i = 0; i < _activeClipSplits.Length; i++)
                {
                    if (u < _activeClipSplits[i]) return _activeClip[i];
                }
                return _activeClip[_activeClip.Length - 1];
            }
            int idx = Mathf.Clamp(Mathf.FloorToInt(u * _activeClip.Length), 0, _activeClip.Length - 1);
            return _activeClip[idx] ?? _activeClip[0];
        }

        private void ApplyFrameForPose(PoseState pose, bool force = false)
        {
            switch (pose)
            {
                case PoseState.AttackA:
                case PoseState.AttackB:
                case PoseState.AttackC:
                {
                    int ci = pose == PoseState.AttackA ? 0 : (pose == PoseState.AttackB ? 1 : 2);
                    var seq = ActiveAttackFramesForCombo(ci);
                    Sprite s = seq != null ? seq[seq.Length - 1] : (ci == 1 ? ActiveAttack2 : ActiveAttack);
                    ApplyFrame(s, IsAlternateFormActive ? null : (ci == 1 ? attack2FingerSprite : attackFingerSprite),
                        ci == 1 ? attack2Grip : attackGrip, ci == 1 ? attack2Shoulder : attackShoulder, force);
                    break;
                }
                case PoseState.Skill:
                {
                    var seq = ActiveSkillFrames(false);
                    Sprite s = seq != null ? seq[0] : (skillSprite != null ? skillSprite : ActiveAttack2);
                    ApplyFrame(s, null, attack2Grip, attack2Shoulder, force);
                    break;
                }
                case PoseState.SkillRecast:
                {
                    var seq = ActiveSkillFrames(true);
                    Sprite s = seq != null ? seq[0] : ActiveAttack2;
                    ApplyFrame(s, null, attack2Grip, attack2Shoulder, force);
                    break;
                }
                case PoseState.Hurt:
                {
                    var hf = ActiveHurtFrames;
                    ApplyFrame(HasFrames(hf) ? hf[0] : ActiveHurt, IsAlternateFormActive ? null : hurtFingerSprite, hurtGrip, hurtShoulder, force);
                    break;
                }
                case PoseState.Jump:
                {
                    var jf = ActiveJumpFrames;
                    ApplyFrame(HasFrames(jf) ? jf[0] : ActiveRun(0), null, idleGrip, idleShoulder, force);
                    break;
                }
                case PoseState.Dodge:
                {
                    var df = ActiveDodgeFrames;
                    ApplyFrame(HasFrames(df) ? df[Mathf.Min(1, df.Length - 1)] : ActiveRun(0), null, idleGrip, idleShoulder, force);
                    break;
                }
                case PoseState.Run:
                {
                    int len = HasFrames(ActiveRunFrames) ? ActiveRunFrames.Length : 1;
                    int fi = Mathf.FloorToInt(_stridePhase) % len;
                    Sprite rf = (!IsAlternateFormActive && runFingerSprites != null && fi < runFingerSprites.Length) ? runFingerSprites[fi] : null;
                    Vector2 rg = (runGrips != null && fi < runGrips.Length) ? runGrips[fi] : idleGrip;
                    ApplyFrame(ActiveRun(fi), rf, rg, ActiveRunShoulder(fi), force);
                    break;
                }
                default:
                    ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, idleShoulder, force);
                    break;
            }
        }

        public void PlayAnticipationPose(float startupSeconds, AttackMotionStyle style)
        {
            _anticipationDuration = Mathf.Max(0.04f, startupSeconds);
            _anticipationTimer = _anticipationDuration;
            _activeStyle = style;
            _swingTimer = -1f;
            _activeClip = null;
            _poseLockTimer = Mathf.Max(_poseLockTimer, startupSeconds + 0.05f);
            CurrentPose = PoseState.Idle;
            ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, idleShoulder);
        }

        // 5-frame attack clip layout: windup/in-between/STRIKE/in-between/recover.
        // 3-frame legacy layout: windup/STRIKE/recover.
        private static int StrikeFrameIndex(Sprite[] seq)
            => seq.Length >= 5 ? 2 : Mathf.Max(0, seq.Length - 2);

        private static Sprite[] Slice(Sprite[] seq, int start, int count)
        {
            var part = new Sprite[count];
            System.Array.Copy(seq, start, part, 0, count);
            return part;
        }

        public void PlayAttackWindup(int comboIdx, float startupSeconds, AttackMotionStyle style = AttackMotionStyle.HorizontalStrike)
        {
            var seq = ActiveAttackFramesForCombo(comboIdx);
            if (seq == null)
            {
                PlayAnticipationPose(startupSeconds, style);
                return;
            }
            _anticipationDuration = Mathf.Max(0.04f, startupSeconds);
            _anticipationTimer = _anticipationDuration;
            _activeStyle = style;
            _swingTimer = -1f;
            CurrentPose = ComboIdxToPose(comboIdx);
            _poseLockTimer = Mathf.Max(_poseLockTimer, startupSeconds + 0.04f);
            // v43: play windup + in-between frames during startup.
            // Before this, windup held seq[0] and strike jumped straight
            // to the recover frame seq[last], so the hand-drawn strike
            // frame (_mid, hammer extended) never appeared in engine
            // and the hammer could never visually reach the shield.
            int strikeIdx = StrikeFrameIndex(seq);
            if (strikeIdx >= 2)
                StartClip(Slice(seq, 0, strikeIdx), startupSeconds, new[] { 0.62f });
            else
                ApplyFrame(seq[0], null, attackGrip, attackShoulder, force: true);
        }

        public void PlayAttackStrike(int comboIdx, float lockSeconds, AttackMotionStyle style = AttackMotionStyle.HorizontalStrike)
        {
            var seq = ActiveAttackFramesForCombo(comboIdx);
            if (seq == null)
            {
                PlayAttackPose(lockSeconds, useSecondaryPose: (comboIdx % 2) == 1, style: style);
                return;
            }
            _anticipationTimer = 0f;
            _activeStyle = style;
            _swingDuration = Mathf.Max(0.10f, lockSeconds);
            _swingTimer = 0f;
            CurrentPose = ComboIdxToPose(comboIdx);
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            // v43: strike frame first (hammer extended, synced to the
            // hitbox that fires this same frame), then in-between,
            // then recover. See PlayAttackWindup note.
            int strikeIdx = StrikeFrameIndex(seq);
            var tail = Slice(seq, strikeIdx, seq.Length - strikeIdx);
            if (tail.Length >= 3)
                // v44: strike (peak) frame held ~75ms, in-between
                // ~90ms, recover takes the rest. Was 45% of the lock
                // (154-219ms frozen peak, QC v43).
                StartClip(tail, lockSeconds, new[]
                {
                    Mathf.Clamp01(0.075f / lockSeconds),
                    Mathf.Clamp01(0.165f / lockSeconds)
                });
            else if (tail.Length == 2)
                StartClip(tail, lockSeconds, new[] { 0.55f });
            else
                ApplyFrame(tail[0], null, attackGrip, attackShoulder, force: true);
        }

        public void PlayAttackClip(int comboIdx, float lockSeconds, AttackMotionStyle style = AttackMotionStyle.HorizontalStrike)
        {
            var seq = ActiveAttackFramesForCombo(comboIdx);
            if (seq == null)
            {
                PlayAttackPose(lockSeconds, useSecondaryPose: (comboIdx % 2) == 1, style: style);
                return;
            }
            _anticipationTimer = 0f;
            _activeStyle = style;
            _swingDuration = Mathf.Max(0.10f, lockSeconds);
            _swingTimer = 0f;
            CurrentPose = ComboIdxToPose(comboIdx);
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            if (seq.Length == 2)
                StartClip(seq, lockSeconds, new[] { 0.30f });
            else if (seq.Length == 3)
                StartClip(seq, lockSeconds, new[] { 0.32f, 0.62f });
            else if (seq.Length == 5)
                // windup, in-between, strike (starts at 0.32 like 3-frame clips), in-between, recover
                StartClip(seq, lockSeconds, new[] { 0.16f, 0.32f, 0.55f, 0.75f });
            else
                StartClip(seq, lockSeconds);
        }

        public void CancelAnticipation()
        {
            _anticipationTimer = 0f;
            _activeClip = null;
            if (_poseLockTimer > 0f && CurrentPose == PoseState.Idle)
                _poseLockTimer = 0f;
        }

        public void TriggerLandingSquash(float duration = 0.10f)
        {
            _landingSquashDuration = Mathf.Max(0.05f, duration);
            _landingSquashTimer = _landingSquashDuration;
        }

        public void PlayAttackPose(float lockSeconds, bool useSecondaryPose, float startAngleDeg = 65f, float endAngleDeg = -35f, AttackMotionStyle style = AttackMotionStyle.HorizontalStrike)
        {
            _anticipationTimer = 0f;
            bool effSecondary = useSecondaryPose && _weaponId != WeaponId.NailPistol;
            int ci = effSecondary ? 1 : 0;
            var seq = ActiveAttackFramesForCombo(ci);
            CurrentPose = effSecondary ? PoseState.AttackB : PoseState.AttackA;
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            _swingDuration = Mathf.Max(0.10f, lockSeconds);
            _swingTimer = 0f;
            _swingStartDeg = startAngleDeg;
            _swingEndDeg = endAngleDeg;
            _activeStyle = style;
            _activeClip = null;

            if (seq != null)
            {
                ApplyFrame(seq[seq.Length - 1], null, effSecondary ? attack2Grip : attackGrip, effSecondary ? attack2Shoulder : attackShoulder, force: true);
                return;
            }
            if (effSecondary)
                ApplyFrame(ActiveAttack2, IsAlternateFormActive ? null : attack2FingerSprite, attack2Grip, attack2Shoulder);
            else
                ApplyFrame(ActiveAttack, IsAlternateFormActive ? null : attackFingerSprite, attackGrip, attackShoulder);
        }

        public void PlaySkillClip(float lockSeconds, bool isRecast = false)
        {
            _anticipationTimer = 0f;
            CurrentPose = isRecast ? PoseState.SkillRecast : PoseState.Skill;
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            _swingDuration = Mathf.Max(0.14f, lockSeconds);
            _swingTimer = 0f;
            _activeStyle = AttackMotionStyle.HorizontalStrike;

            var seq = ActiveSkillFrames(isRecast);
            if (seq != null)
            {
                StartClip(seq, lockSeconds);
                return;
            }
            _activeClip = null;
            Sprite s = skillSprite != null ? skillSprite : ActiveAttack2;
            ApplyFrame(s, null, attack2Grip, attack2Shoulder, force: true);
        }

        public void PlaySkillPose(float lockSeconds) => PlaySkillClip(lockSeconds, isRecast: false);

        // Ailisi: hold the charge pose while Luo charges his skill
        public void PlayChargePose(float lockSeconds)
        {
            _anticipationTimer = 0f;
            CurrentPose = PoseState.Skill;
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            _swingDuration = Mathf.Max(0.14f, lockSeconds);
            _swingTimer = 0f;
            _activeClip = null;
            Sprite s = skillChargeSprite != null ? skillChargeSprite
                : (skillFrames != null && skillFrames.Length > 0 ? skillFrames[0] : ActiveAttack2);
            ApplyFrame(s, null, attack2Grip, attack2Shoulder, force: true);
        }

        public void PlayHurtPose(float lockSeconds)
        {
            _anticipationTimer = 0f;
            _swingTimer = -1f;
            CurrentPose = PoseState.Hurt;
            _poseLockTimer = lockSeconds;
            TriggerFlash(new Color(1f, 0.45f, 0.42f, 1f), 0.14f);

            var hf = ActiveHurtFrames;
            if (HasFrames(hf))
            {
                StartClip(hf, lockSeconds);
                return;
            }
            _activeClip = null;
            ApplyFrame(ActiveHurt, IsAlternateFormActive ? null : hurtFingerSprite, hurtGrip, hurtShoulder);
        }

        // v44: riot-shield brace. The shield stays up and vertical:
        // idle pose, small backward lean + squash, no hurt clip
        // (its frames flip the shield behind the body) and no
        // whole-body red flash.
        public void PlayShieldBracePose(float lockSeconds)
        {
            _anticipationTimer = 0f;
            _swingTimer = -1f;
            _activeClip = null;
            CurrentPose = PoseState.Hurt;
            _poseLockTimer = lockSeconds;
            _braceDuration = Mathf.Max(0.05f, lockSeconds);
            _braceTimer = _braceDuration;
            _flashTimer = 0f;
            if (bodyRenderer != null) bodyRenderer.color = Color.white;
            ApplyFrame(ActiveIdle, null, hurtGrip, hurtShoulder, force: true);
        }

        public void TriggerFlash(Color tint, float duration = 0.10f)
        {
            _flashTimer = duration;
            if (bodyRenderer != null) bodyRenderer.color = tint;
        }

        public void TickLocomotion(float worldSpeedX, float maxMoveSpeed, bool grounded, float dt,
            bool isDashing = false, float dashProgress01 = 0f, float verticalVel = 0f)
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && bodyRenderer != null)
                    bodyRenderer.color = Color.white;
            }

            if (_ghostTimer > 0f && fingerOverlayRenderer != null)
            {
                _ghostTimer -= dt;
                float ga = 0.34f * Mathf.Clamp01(_ghostTimer / 0.07f);
                fingerOverlayRenderer.color = new Color(1f, 0.82f, 0.55f, ga);
                if (_ghostTimer <= 0f)
                {
                    fingerOverlayRenderer.enabled = false;
                    fingerOverlayRenderer.sprite = null;
                }
            }

            float absSpeed = Mathf.Abs(worldSpeedX);

            if (isDashing && HasFrames(ActiveDodgeFrames))
            {
                // Dodge always breaks into its dedicated 3-frame dodge animation immediately!
                _activeClip = null;
                _poseLockTimer = 0f;
                CurrentPose = PoseState.Dodge;
                var df = ActiveDodgeFrames;
                int di = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(dashProgress01) * df.Length), 0, df.Length - 1);
                ApplyFrame(df[di], null, idleGrip, idleShoulder);
            }
            else if (_poseLockTimer > 0f)
            {
                _poseLockTimer -= dt;
                if (_activeClip != null)
                {
                    _clipElapsed += dt;
                    Sprite cs = EvaluateActiveClip();
                    if (cs != null) ApplyFrame(cs, null, attackGrip, attackShoulder);
                    if (_poseLockTimer <= 0f) _activeClip = null;
                }
            }
            else
            {
                _activeClip = null;
                if (!grounded)
                {
                    CurrentPose = PoseState.Jump;
                    var jf = ActiveJumpFrames;
                    if (HasFrames(jf))
                    {
                        float jumpU;
                        if (CurrentAltitude < 0.25f && verticalVel > 2f) jumpU = 0f;
                        else if (verticalVel > 5f) jumpU = 0.22f;
                        else if (verticalVel > 1.5f) jumpU = 0.42f;
                        else if (verticalVel >= -1.5f) jumpU = 0.58f;
                        else if (verticalVel >= -5f) jumpU = 0.78f;
                        else jumpU = 0.95f;
                        int ji = Mathf.Clamp(Mathf.FloorToInt(jumpU * jf.Length), 0, jf.Length - 1);
                        ApplyFrame(jf[ji], null, idleGrip, idleShoulder);
                    }
                    else
                    {
                        ApplyFrame(ActiveRun(0), null, idleGrip, ActiveRunShoulder(0));
                    }
                }
                else if (isDashing)
                {
                    CurrentPose = PoseState.Dodge;
                    ApplyFrame(ActiveRun(0), null, idleGrip, ActiveRunShoulder(0));
                }
                else if (absSpeed > 0.35f)
                {
                    int runCount = HasFrames(ActiveRunFrames) ? ActiveRunFrames.Length : 1;
                    float rate = Mathf.Clamp(absSpeed * strideRateMultiplier * (runCount / 6f), runCount >= 6 ? 7.8f * (runCount / 6f) : 4.8f, runCount >= 6 ? 13.5f * (runCount / 6f) : 9.2f);
                    _stridePhase += rate * dt;
                    int frameIdx = Mathf.FloorToInt(_stridePhase) % runCount;
                    CurrentPose = PoseState.Run;
                    Sprite rFng = (!IsAlternateFormActive && runFingerSprites != null && frameIdx < runFingerSprites.Length) ? runFingerSprites[frameIdx] : null;
                    Vector2 rGrp = (runGrips != null && frameIdx < runGrips.Length) ? runGrips[frameIdx] : idleGrip;
                    ApplyFrame(ActiveRun(frameIdx), rFng, rGrp, ActiveRunShoulder(frameIdx));
                }
                else
                {
                    CurrentPose = PoseState.Idle;
                    _stridePhase = 0f;
                    ApplyFrame(CurrentIdleFrame(), ActiveIdleFinger, idleGrip, idleShoulder);
                }
            }

            if (visualRoot != null)
            {
                float sx = _baseScale.x * _frameScale * (scaleBoostOnAlternateForm && IsAlternateFormActive ? 1.06f : 1f);
                float sy = _baseScale.y * _frameScale * (scaleBoostOnAlternateForm && IsAlternateFormActive ? 1.05f : 1f);
                Vector3 localPos = Vector3.zero;
                float bodyTiltDeg = 0f;

                if (_anticipationTimer > 0f)
                {
                    _anticipationTimer -= dt;
                    if (!HasFrames(ActiveAttackFramesForCombo(0)))
                    {
                        float wt = 1f - Mathf.Clamp01(_anticipationTimer / _anticipationDuration);
                        float eCoil = Ease.OutCubic(wt);
                        bodyTiltDeg = Mathf.Lerp(0f, -8f, eCoil) * -Facing;
                        localPos.x = -Facing * 0.10f * eCoil;
                        sx *= Mathf.Lerp(1f, 1.04f, eCoil);
                        sy *= Mathf.Lerp(1f, 0.95f, eCoil);
                    }
                }
                else if (_swingTimer >= 0f && (CurrentPose == PoseState.AttackA || CurrentPose == PoseState.AttackB || CurrentPose == PoseState.AttackC || CurrentPose == PoseState.Skill || CurrentPose == PoseState.SkillRecast))
                {
                    _swingTimer += dt;
                    float t = Mathf.Clamp01(_swingTimer / Mathf.Max(0.05f, _swingDuration));
                    // Multi-frame hand-drawn skills/attacks already convey motion — keep body squash subtle and clean!
                    if (CurrentPose == PoseState.Skill || CurrentPose == PoseState.SkillRecast)
                    {
                        float pulse = Mathf.Sin(t * Mathf.PI);
                        sx *= 1f + 0.03f * pulse;
                        sy *= 1f - 0.02f * pulse;
                    }
                    else
                    {
                        float punch = 1f - t;
                        sx *= 1f + 0.035f * punch;
                        sy *= 1f - 0.025f * punch;
                    }
                    if (t >= 1f) _swingTimer = -1f;
                }
                else if (CurrentPose == PoseState.Hurt)
                {
                    if (!HasFrames(ActiveHurtFrames))
                    {
                        sx *= 0.95f;
                        sy *= 1.04f;
                    }
                }
                else if (CurrentPose == PoseState.Dodge)
                {
                    if (!HasFrames(ActiveDodgeFrames))
                        bodyTiltDeg = -9f * Facing;
                    sx *= 1.03f;
                    sy *= 0.97f;
                }
                else if (CurrentPose == PoseState.Run && grounded && absSpeed > 0.35f)
                {
                    int runCount = HasFrames(ActiveRunFrames) ? ActiveRunFrames.Length : 1;
                    float bobMul = runCount >= 6 ? 0.55f : 1.0f;
                    localPos.y = Mathf.Abs(Mathf.Sin(_stridePhase * Mathf.PI * (runCount >= 6 ? 0.333f : 0.5f))) * strideBobHeight * bobMul;
                    bodyTiltDeg = -runForwardLeanDeg * Facing;
                }
                else if (CurrentPose == PoseState.Idle)
                {
                    // Smooth procedural breathing on the single idle frame:
                    // gentle vertical bob + squash, phase-offset per character.
                    float phase = (transform.position.x * 1.37f + transform.position.y * 2.11f);
                    float s = Mathf.Sin(Time.time * 2.4f + phase);
                    localPos.y += s * 0.022f;
                    sy *= 1f + s * 0.016f;
                    sx *= 1f - s * 0.008f;
                }

                if (_braceTimer > 0f)
                {
                    _braceTimer -= dt;
                    float bt = 1f - Mathf.Clamp01(_braceTimer / _braceDuration);
                    float brace = Mathf.Sin(Mathf.Clamp01(bt) * Mathf.PI);
                    bodyTiltDeg = 4.5f * Facing * brace;
                    localPos.x = -Facing * 0.05f * brace;
                    sx *= 1f - 0.03f * brace;
                    sy *= 1f - 0.02f * brace;
                }

                if (_landingSquashTimer > 0f)
                {
                    _landingSquashTimer -= dt;
                    float lt = 1f - Mathf.Clamp01(_landingSquashTimer / _landingSquashDuration);
                    float e = Ease.OutCubic(lt);
                    sy *= Mathf.Lerp(0.87f, 1f, e);
                    sx *= Mathf.Lerp(1.10f, 1f, e);
                }

                localPos.y += CurrentAltitude;
                visualRoot.localPosition = localPos;
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, bodyTiltDeg);
                visualRoot.localScale = new Vector3(sx * Facing, sy, 1f);
            }
            UpdateDepthSorting(transform.position.y);

            if (IsUsingModularArm)
            {
                weaponArmPivot.localPosition = _currentActiveShoulder;
                weaponArmPivot.localRotation = Quaternion.Euler(0f, 0f, _armRestAngle);
                if (weaponPivot != null)
                {
                    weaponPivot.localPosition = armHandLocalOffset + _weaponGripOffset;
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, _restWeaponAngle);
                }
            }
            else if (weaponPivot != null)
            {
                weaponPivot.localPosition = _currentActiveGrip + _weaponGripOffset;
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, _restWeaponAngle);
            }

            if (shoulderCannonPivot != null && shoulderCannonRenderer != null && shoulderCannonRenderer.enabled)
            {
                if (_cannonRecoilTimer > 0f) _cannonRecoilTimer -= dt;
                float kick = _cannonRecoilTimer > 0f ? -0.14f : 0f;
                float bob = Mathf.Sin(Time.time * 5.0f) * 0.04f;
                shoulderCannonPivot.localPosition = new Vector3(-0.08f + kick, 1.48f + bob, 0f);
            }

            if (shadowTransform != null)
            {
                float heightAboveGround = Mathf.Max(0f, CurrentAltitude);
                float shrink = Mathf.Clamp(1f - heightAboveGround * 0.14f, 0.42f, 1f);
                shadowTransform.position = new Vector3(transform.position.x, transform.position.y + 0.04f, 0f);
                shadowTransform.localScale = new Vector3(1.15f * shrink, 0.85f * shrink, 1f);
            }
        }

        private void ApplyFrame(Sprite bodySpr, Sprite fingerSpr, Vector2 gripLocal, Vector2 shoulderLocal, bool force = false)
        {
            if (bodyRenderer != null && bodySpr != null && bodyRenderer.sprite != bodySpr)
            {
                // v44 in-between: ghost the outgoing Luo swing pose
                // for 70ms so the hammer sweeps instead of teleporting
                // between hand-drawn frames.
                if (IsLuoAttackFrame(bodyRenderer.sprite) && IsLuoAttackFrame(bodySpr)
                    && fingerOverlayRenderer != null)
                {
                    fingerOverlayRenderer.sprite = bodyRenderer.sprite;
                    fingerOverlayRenderer.color = new Color(1f, 0.82f, 0.55f, 0.34f);
                    fingerOverlayRenderer.enabled = true;
                    _ghostTimer = 0.07f;
                }
                bodyRenderer.sprite = bodySpr;
                _frameScale = LuoFrameScale(bodySpr);
            }
            else if (force && bodySpr != null)
            {
                _frameScale = LuoFrameScale(bodySpr);
            }

            bool useModular = IsUsingModularArm;
            if (fingerOverlayRenderer != null && _ghostTimer <= 0f)
            {
                fingerOverlayRenderer.sprite = fingerSpr;
                fingerOverlayRenderer.enabled = !IsAlternateFormActive && !useModular && fingerSpr != null && weaponRenderer != null && weaponRenderer.enabled;
            }

            _currentActiveGrip = gripLocal;
            _currentActiveShoulder = shoulderLocal;
        }
    }
}
