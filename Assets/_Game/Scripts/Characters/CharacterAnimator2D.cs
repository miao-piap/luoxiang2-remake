using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Multi-frame 2D character animator supporting:
    /// - 4-phase distance-synced stride run cycle (zero sliding!).
    /// - Per-frame exact palm weapon grip + Finger-Over-Handle mask.
    /// - Alternate Transformation Sprite Set (Luo Xiang's Shirtless Red-Hot Berserk Form, locking out held weapon!).
    /// - Mounted Dwarven Rune Shoulder Cannon visual with firing recoil for Xia Weisong's Forge Overdrive!
    /// </summary>
    public sealed class CharacterAnimator2D : MonoBehaviour
    {
        [Header("Normal 8-Frame Pose Set")]
        public Sprite idleSprite;
        public Sprite[] runFrames;
        public Sprite attackSprite;
        public Sprite attack2Sprite;
        public Sprite hurtSprite;
        public Sprite skillSprite;

        [Header("Armed Body 8-Frame Pose Set (far arm hidden for Modular Weapon-Arm Rig)")]
        public Sprite armedIdleSprite;
        public Sprite[] armedRunFrames;
        public Sprite armedAttackSprite;
        public Sprite armedAttack2Sprite;
        public Sprite armedHurtSprite;

        [Header("Alternate Form 8-Frame Pose Set (Luo Shirtless Red-Hot Rage)")]
        public Sprite altIdleSprite;
        public Sprite[] altRunFrames;
        public Sprite altAttackSprite;
        public Sprite altAttack2Sprite;
        public Sprite altHurtSprite;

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
        public float strideRateMultiplier = 1.28f;
        public float strideBobHeight = 0.05f;
        public float runForwardLeanDeg = 4.5f;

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

        /// <summary>
        /// 2.5D Belt-Scroller depth sorting: actors lower on screen (more negative Y) render in front.
        /// </summary>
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
            RefreshWeaponVisibility();
            // Force immediate sprite refresh
            _poseLockTimer = 0f;
            ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, idleShoulder, force: true);
        }

        public void SetShoulderCannonActive(bool active)
        {
            if (shoulderCannonRenderer != null)
                shoulderCannonRenderer.enabled = active;
        }

        public void TriggerShoulderCannonRecoil()
        {
            _cannonRecoilTimer = 0.14f;
        }

        public void SetWeaponSprite(Sprite sprite, float scale = 0.44f, float restAngleDeg = 28f)
        {
            SetWeaponContext(_heroId, _weaponId, sprite, scale, 0f, restAngleDeg, Vector2.zero);
        }

        public void SetWeaponContext(HeroId hero, WeaponId weapon, Sprite sprite, float scale, float restAngleDeg, Vector2 gripOffset)
        {
            SetWeaponContext(hero, weapon, sprite, scale, 0f, restAngleDeg, gripOffset);
        }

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

            if (weaponArmRenderer != null)
                weaponArmRenderer.enabled = useModular;
            if (weaponArmFingersRenderer != null)
                weaponArmFingersRenderer.enabled = useModular && weaponArmFingersRenderer.sprite != null;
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

        private Sprite ActiveIdle =>
            (IsAlternateFormActive && altIdleSprite != null) ? altIdleSprite
            : (IsUsingModularArm && armedIdleSprite != null) ? armedIdleSprite
            : idleSprite;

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
            if (IsAlternateFormActive && altRunFrames != null && i < altRunFrames.Length && altRunFrames[i] != null)
                return altRunFrames[i];
            if (IsUsingModularArm && armedRunFrames != null && i < armedRunFrames.Length && armedRunFrames[i] != null)
                return armedRunFrames[i];
            if (runFrames != null && i < runFrames.Length && runFrames[i] != null)
                return runFrames[i];
            return ActiveIdle;
        }

        private Vector2 ActiveRunShoulder(int i) =>
            (runShoulders != null && i < runShoulders.Length) ? runShoulders[i] : idleShoulder;

        private void ApplyFrameForPose(PoseState pose, bool force = false)
        {
            switch (pose)
            {
                case PoseState.AttackA:
                    ApplyFrame(ActiveAttack, IsAlternateFormActive ? null : attackFingerSprite, attackGrip, attackShoulder, force);
                    break;
                case PoseState.AttackB:
                    ApplyFrame(ActiveAttack2, IsAlternateFormActive ? null : attack2FingerSprite, attack2Grip, attack2Shoulder, force);
                    break;
                case PoseState.Hurt:
                    ApplyFrame(ActiveHurt, IsAlternateFormActive ? null : hurtFingerSprite, hurtGrip, hurtShoulder, force);
                    break;
                case PoseState.Run:
                    int fi = Mathf.FloorToInt(_stridePhase) % 4;
                    Sprite rf = (!IsAlternateFormActive && runFingerSprites != null && fi < runFingerSprites.Length) ? runFingerSprites[fi] : null;
                    Vector2 rg = (runGrips != null && fi < runGrips.Length) ? runGrips[fi] : idleGrip;
                    ApplyFrame(ActiveRun(fi), rf, rg, ActiveRunShoulder(fi), force);
                    break;
                default:
                    ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, idleShoulder, force);
                    break;
            }
        }
        private Sprite ActiveIdleFinger => IsAlternateFormActive ? null : idleFingerSprite;

        public void PlayAnticipationPose(float startupSeconds, AttackMotionStyle style)
        {
            _anticipationDuration = Mathf.Max(0.04f, startupSeconds);
            _anticipationTimer = _anticipationDuration;
            _activeStyle = style;
            _swingTimer = -1f;
            _poseLockTimer = Mathf.Max(_poseLockTimer, startupSeconds + 0.05f);
            CurrentPose = PoseState.Idle;
            ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, idleShoulder);
        }

        public void CancelAnticipation()
        {
            _anticipationTimer = 0f;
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
            // NailPistol always stays on forward-aim attackSprite/attackGrip (never downward melee attack2!)
            bool effSecondary = useSecondaryPose && _weaponId != WeaponId.NailPistol;
            CurrentPose = effSecondary ? PoseState.AttackB : PoseState.AttackA;
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            _swingDuration = Mathf.Max(0.10f, lockSeconds);
            _swingTimer = 0f;
            _swingStartDeg = startAngleDeg;
            _swingEndDeg = endAngleDeg;
            _activeStyle = style;

            if (effSecondary)
                ApplyFrame(ActiveAttack2, IsAlternateFormActive ? null : attack2FingerSprite, attack2Grip, attack2Shoulder);
            else
                ApplyFrame(ActiveAttack, IsAlternateFormActive ? null : attackFingerSprite, attackGrip, attackShoulder);
        }

        public void PlaySkillPose(float lockSeconds)
        {
            _anticipationTimer = 0f;
            CurrentPose = PoseState.AttackB;
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            _swingDuration = Mathf.Max(0.14f, lockSeconds);
            _swingTimer = 0f;
            _activeStyle = AttackMotionStyle.OverheadSmash;
            Sprite s = skillSprite != null ? skillSprite : ActiveAttack2;
            ApplyFrame(s, null, attack2Grip, attack2Shoulder, force: true);
        }

        public void PlayHurtPose(float lockSeconds)
        {
            CurrentPose = PoseState.Hurt;
            _poseLockTimer = lockSeconds;
            TriggerFlash(new Color(1f, 0.45f, 0.42f, 1f), 0.14f);
            ApplyFrame(ActiveHurt, IsAlternateFormActive ? null : hurtFingerSprite, hurtGrip, hurtShoulder);
        }

        public void TriggerFlash(Color tint, float duration = 0.10f)
        {
            _flashTimer = duration;
            if (bodyRenderer != null) bodyRenderer.color = tint;
        }

        public void TickLocomotion(float worldSpeedX, float maxMoveSpeed, bool grounded, float dt, bool isDashing = false)
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && bodyRenderer != null)
                    bodyRenderer.color = Color.white;
            }

            float absSpeed = Mathf.Abs(worldSpeedX);

            if (_poseLockTimer > 0f)
            {
                _poseLockTimer -= dt;
            }
            else
            {
                if (!grounded)
                {
                    CurrentPose = PoseState.Run;
                    Sprite airFng = (!IsAlternateFormActive && runFingerSprites != null && runFingerSprites.Length > 0) ? runFingerSprites[0] : null;
                    Vector2 airGrp = (runGrips != null && runGrips.Length > 0) ? runGrips[0] : idleGrip;
                    ApplyFrame(ActiveRun(0), airFng, airGrp, ActiveRunShoulder(0));
                }
                else if (isDashing)
                {
                    // Hold ONE crisp lunge pose during Dash — NEVER strobe run frames at 30+ FPS!
                    CurrentPose = PoseState.Run;
                    Sprite dFng = (!IsAlternateFormActive && runFingerSprites != null && runFingerSprites.Length > 0) ? runFingerSprites[0] : null;
                    Vector2 dGrp = (runGrips != null && runGrips.Length > 0) ? runGrips[0] : idleGrip;
                    ApplyFrame(ActiveRun(0), dFng, dGrp, ActiveRunShoulder(0));
                }
                else if (absSpeed > 0.35f)
                {
                    float rate = Mathf.Clamp(absSpeed * strideRateMultiplier, 4.8f, 9.2f);
                    _stridePhase += rate * dt;
                    int frameIdx = Mathf.FloorToInt(_stridePhase) % 4;
                    CurrentPose = PoseState.Run;
                    Sprite rFng = (!IsAlternateFormActive && runFingerSprites != null && frameIdx < runFingerSprites.Length) ? runFingerSprites[frameIdx] : null;
                    Vector2 rGrp = (runGrips != null && frameIdx < runGrips.Length) ? runGrips[frameIdx] : idleGrip;
                    ApplyFrame(ActiveRun(frameIdx), rFng, rGrp, ActiveRunShoulder(frameIdx));
                }
                else
                {
                    CurrentPose = PoseState.Idle;
                    _stridePhase = 0f;
                    ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, idleShoulder);
                }
            }

            if (visualRoot != null)
            {
                float sx = _baseScale.x * (scaleBoostOnAlternateForm && IsAlternateFormActive ? 1.06f : 1f);
                float sy = _baseScale.y * (scaleBoostOnAlternateForm && IsAlternateFormActive ? 1.05f : 1f);
                Vector3 localPos = Vector3.zero;
                float bodyTiltDeg = 0f;

                if (_anticipationTimer > 0f)
                {
                    _anticipationTimer -= dt;
                    float wt = 1f - Mathf.Clamp01(_anticipationTimer / _anticipationDuration);
                    float eCoil = Ease.OutCubic(wt);
                    bodyTiltDeg = Mathf.Lerp(0f, -11f, eCoil) * -Facing;
                    localPos.x = -Facing * 0.14f * eCoil;
                    if (wt > 0.70f)
                        localPos.x += Mathf.Sin(Time.unscaledTime * 68f) * 0.025f;
                    sx *= Mathf.Lerp(1f, 1.05f, eCoil);
                    sy *= Mathf.Lerp(1f, 0.94f, eCoil);
                }
                else if (_swingTimer >= 0f && (CurrentPose == PoseState.AttackA || CurrentPose == PoseState.AttackB))
                {
                    float t = Mathf.Clamp01(_swingTimer / Mathf.Max(0.05f, _swingDuration));
                    switch (_activeStyle)
                    {
                        case AttackMotionStyle.OverheadSmash:
                            if (t < 0.32f)
                            {
                                float w = t / 0.32f;
                                bodyTiltDeg = Mathf.Lerp(0f, -10f, w) * -Facing;
                                sx *= 0.96f;
                                sy *= 1.05f;
                            }
                            else
                            {
                                float s = (t - 0.32f) / 0.68f;
                                bodyTiltDeg = Mathf.Lerp(-10f, 12f, s) * -Facing;
                                sx *= Mathf.Lerp(1.05f, 1.09f, s);
                                sy *= Mathf.Lerp(0.96f, 0.90f, s);
                            }
                            break;

                        case AttackMotionStyle.UppercutLaunch:
                            bodyTiltDeg = -10f * -Facing;
                            sx *= 0.92f;
                            sy *= 1.13f;
                            break;

                        case AttackMotionStyle.Whirlwind360:
                            float spinCos = Mathf.Cos(t * Mathf.PI * 2f);
                            sx *= Mathf.Sign(spinCos) * Mathf.Max(0.35f, Mathf.Abs(spinCos));
                            sy *= 0.95f;
                            break;

                        case AttackMotionStyle.SlideCharge:
                            localPos.y = -0.06f;
                            bodyTiltDeg = -14f * -Facing;
                            sx *= 1.06f;
                            sy *= 0.92f;
                            break;

                        case AttackMotionStyle.HookPull:
                            float stretch = t < 0.45f ? (t / 0.45f) : (1f - (t - 0.45f) / 0.55f);
                            localPos.x = Facing * 0.20f * stretch;
                            sx *= 1.05f;
                            break;

                        case AttackMotionStyle.ShotgunNailFan:
                            float kick = 1f - t;
                            bodyTiltDeg = -8f * kick * -Facing;
                            localPos.x = -Facing * 0.08f * kick;
                            break;

                        case AttackMotionStyle.BackflipSnipe:
                            // Grounded acrobatic back-hop lean (NEVER flips upside down around feet pivot!)
                            float hopArc = Mathf.Sin(t * Mathf.PI);
                            bodyTiltDeg = hopArc * 14f * Facing;
                            localPos.y = hopArc * 0.24f;
                            break;

                        default:
                            sx *= 1.05f;
                            sy *= 0.96f;
                            break;
                    }
                }
                else if (CurrentPose == PoseState.Hurt)
                {
                    sx *= 0.95f;
                    sy *= 1.04f;
                }
                else if (CurrentPose == PoseState.Run && grounded && isDashing)
                {
                    bodyTiltDeg = -9f * Facing;
                    sx *= 1.07f;
                    sy *= 0.94f;
                }
                else if (CurrentPose == PoseState.Run && grounded && absSpeed > 0.35f)
                {
                    localPos.y = Mathf.Abs(Mathf.Sin(_stridePhase * Mathf.PI * 0.5f)) * strideBobHeight;
                    bodyTiltDeg = -runForwardLeanDeg * Facing;
                    sy *= 1f - 0.02f * Mathf.Cos(_stridePhase * Mathf.PI);
                }
                else if (CurrentPose == PoseState.Idle)
                {
                    float breath = Mathf.Sin(Time.time * (IsAlternateFormActive ? 5.5f : 3.2f)) * 0.014f;
                    sy *= 1f + breath;
                    sx *= 1f - breath * 0.5f;
                    if (_weaponId == WeaponId.Hammer)
                        bodyTiltDeg = (_heroId == HeroId.Luo ? 3f : -5f) * -Facing;
                    else if (_weaponId == WeaponId.NailPistol)
                        bodyTiltDeg = 2f * -Facing;
                }

                if (_landingSquashTimer > 0f)
                {
                    _landingSquashTimer -= dt;
                    float lt = 1f - Mathf.Clamp01(_landingSquashTimer / _landingSquashDuration);
                    float e = Ease.OutCubic(lt);
                    sy *= Mathf.Lerp(0.85f, 1f, e);
                    sx *= Mathf.Lerp(1.12f, 1f, e);
                }

                localPos.y += CurrentAltitude;
                visualRoot.localPosition = localPos;
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, bodyTiltDeg);
                visualRoot.localScale = new Vector3(sx * Facing, sy, 1f);
            }
            UpdateDepthSorting(transform.position.y);

            // 2-Joint Modular Weapon-Arm Kinematics (Shoulder weaponArmPivot + Wrist weaponPivot)!
            if (IsUsingModularArm)
            {
                Vector2 shPos = _currentActiveShoulder;
                float armAng = _armRestAngle;
                float wristAng = _restWeaponAngle;

                if (_anticipationTimer > 0f)
                {
                    float wt = 1f - Mathf.Clamp01(_anticipationTimer / _anticipationDuration);
                    float ew = Ease.OutCubic(wt);
                    if (_weaponId == WeaponId.NailPistol)
                    {
                        shPos += new Vector2(-0.05f * ew, 0f);
                        armAng = _armRestAngle + 2f * ew;
                    }
                    else if (_activeStyle == AttackMotionStyle.UppercutLaunch)
                    {
                        armAng = Mathf.Lerp(_armRestAngle, -62f, ew);
                        wristAng = Mathf.Lerp(_restWeaponAngle, -12f, ew);
                    }
                    else
                    {
                        armAng = Mathf.Lerp(_armRestAngle, _armRestAngle + 52f, ew);
                        wristAng = Mathf.Lerp(_restWeaponAngle, _restWeaponAngle + 24f, ew);
                    }
                }
                else if (_swingTimer >= 0f)
                {
                    _swingTimer += dt;
                    float t = Mathf.Clamp01(_swingTimer / Mathf.Max(0.05f, _swingDuration));
                    float eased = 1f - (1f - t) * (1f - t);

                    if (_activeStyle == AttackMotionStyle.OverheadSmash)
                    {
                        armAng = t < 0.30f
                            ? Mathf.Lerp(_armRestAngle, 96f, t / 0.30f)
                            : Mathf.Lerp(96f, -46f, (t - 0.30f) / 0.70f);
                        wristAng = _restWeaponAngle + (t < 0.30f ? 28f : Mathf.Lerp(28f, -18f, (t - 0.30f) / 0.70f));
                    }
                    else if (_activeStyle == AttackMotionStyle.UppercutLaunch)
                    {
                        armAng = Mathf.Lerp(-58f, 68f, eased);
                        wristAng = _restWeaponAngle + Mathf.Lerp(-16f, 22f, eased);
                    }
                    else if (_activeStyle == AttackMotionStyle.Whirlwind360)
                    {
                        armAng = _armRestAngle + Mathf.Lerp(0f, 360f, t);
                        wristAng = _restWeaponAngle;
                    }
                    else if (_activeStyle == AttackMotionStyle.ShotgunNailFan || _activeStyle == AttackMotionStyle.BackflipSnipe)
                    {
                        float kick = t < 0.32f ? (t / 0.32f) : (1f - (t - 0.32f) / 0.68f);
                        armAng = _armRestAngle + kick * 16f;
                        shPos += new Vector2(-0.07f * kick, 0.01f * kick);
                    }
                    else
                    {
                        armAng = Mathf.Lerp(48f, -34f, eased);
                        wristAng = _restWeaponAngle + Mathf.Lerp(16f, -12f, eased);
                    }
                    if (t >= 1f) _swingTimer = -1f;
                }
                else if (CurrentPose == PoseState.Run)
                {
                    float amp = _weaponId == WeaponId.NailPistol ? 1.5f : 7.5f;
                    armAng += Mathf.Sin(_stridePhase * Mathf.PI) * amp;
                }
                else if (CurrentPose == PoseState.Idle)
                {
                    float amp = _weaponId == WeaponId.NailPistol ? 1.0f : 2.2f;
                    armAng += Mathf.Sin(Time.time * 3.2f) * amp;
                }

                weaponArmPivot.localPosition = shPos;
                weaponArmPivot.localRotation = Quaternion.Euler(0f, 0f, armAng);
                if (weaponPivot != null)
                {
                    weaponPivot.localPosition = armHandLocalOffset + _weaponGripOffset;
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, wristAng);
                }
            }
            else if (weaponPivot != null)
            {
                Vector2 gripPos = _currentActiveGrip + _weaponGripOffset;
                if (_anticipationTimer > 0f)
                {
                    float wt = 1f - Mathf.Clamp01(_anticipationTimer / _anticipationDuration);
                    if (_weaponId == WeaponId.NailPistol)
                    {
                        weaponPivot.localPosition = gripPos + new Vector2(-0.05f * wt, 0f);
                        weaponPivot.localRotation = Quaternion.Euler(0f, 0f, 0f);
                    }
                    else
                    {
                        float cockAng = _activeStyle == AttackMotionStyle.UppercutLaunch ? -48f : (_restWeaponAngle + 34f);
                        weaponPivot.localPosition = gripPos + new Vector2(-0.06f * wt, 0.04f * wt);
                        weaponPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(_restWeaponAngle, cockAng, Ease.OutCubic(wt)));
                    }
                }
                else if (_swingTimer >= 0f)
                {
                    _swingTimer += dt;
                    float t = Mathf.Clamp01(_swingTimer / Mathf.Max(0.05f, _swingDuration));
                    float eased = 1f - (1f - t) * (1f - t);
                    float ang;

                    if (_activeStyle == AttackMotionStyle.OverheadSmash)
                    {
                        ang = t < 0.32f
                            ? Mathf.Lerp(_restWeaponAngle, 145f, t / 0.32f)
                            : Mathf.Lerp(145f, -65f, (t - 0.32f) / 0.68f);
                    }
                    else if (_activeStyle == AttackMotionStyle.UppercutLaunch)
                    {
                        ang = Mathf.Lerp(-65f, 90f, eased);
                    }
                    else if (_activeStyle == AttackMotionStyle.Whirlwind360)
                    {
                        ang = _restWeaponAngle + Mathf.Lerp(0f, 540f, t);
                    }
                    else if (_activeStyle == AttackMotionStyle.ShotgunNailFan)
                    {
                        ang = t < 0.35f ? Mathf.Lerp(0f, 26f, t / 0.35f) : Mathf.Lerp(26f, 0f, (t - 0.35f) / 0.65f);
                        gripPos += new Vector2(-0.08f * (1f - t), 0.03f * (1f - t));
                    }
                    else if (_activeStyle == AttackMotionStyle.BackflipSnipe)
                    {
                        ang = 0f;
                    }
                    else
                    {
                        ang = Mathf.Lerp(_swingStartDeg, _swingEndDeg, eased);
                    }

                    weaponPivot.localPosition = gripPos;
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, ang);
                    if (t >= 1f) _swingTimer = -1f;
                }
                else
                {
                    float runSway = CurrentPose == PoseState.Run ? Mathf.Sin(_stridePhase * Mathf.PI) * (_weaponId == WeaponId.NailPistol ? 3f : 8f) : 0f;
                    weaponPivot.localPosition = gripPos;
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, _restWeaponAngle + runSway);
                }
            }

            // Dwarven Shoulder Cannon floating hover & recoil kick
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
            if (bodyRenderer != null && bodySpr != null && (force || bodyRenderer.sprite != bodySpr))
                bodyRenderer.sprite = bodySpr;

            bool useModular = IsUsingModularArm;
            if (fingerOverlayRenderer != null)
            {
                fingerOverlayRenderer.sprite = fingerSpr;
                fingerOverlayRenderer.enabled = !IsAlternateFormActive && !useModular && fingerSpr != null && weaponRenderer != null && weaponRenderer.enabled;
            }

            _currentActiveGrip = gripLocal;
            _currentActiveShoulder = shoulderLocal;
        }
    }
}
