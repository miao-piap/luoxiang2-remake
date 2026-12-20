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

        [Header("Renderers")]
        public Transform visualRoot;
        public SpriteRenderer bodyRenderer;
        public SpriteRenderer fingerOverlayRenderer;
        public Transform weaponPivot;
        public SpriteRenderer weaponRenderer;
        public Transform shoulderCannonPivot;
        public SpriteRenderer shoulderCannonRenderer;
        public Transform shadowTransform;

        public int Facing { get; private set; } = 1;
        public PoseState CurrentPose { get; private set; } = PoseState.Idle;
        public bool IsAlternateFormActive { get; private set; }

        [Header("Locomotion Stride Style")]
        public float strideRateMultiplier = 1.28f;
        public float strideBobHeight = 0.05f;
        public float runForwardLeanDeg = 4.5f;

        private Sprite _assignedWeaponSprite;
        private HeroId _heroId = HeroId.Luo;
        private WeaponId _weaponId = WeaponId.None;
        private AttackMotionStyle _activeStyle = AttackMotionStyle.HorizontalStrike;
        private Vector2 _weaponGripOffset;
        private float _assignedWeaponScale = 0.44f;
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

        private void Awake()
        {
            if (visualRoot != null)
                _baseScale = new Vector3(Mathf.Abs(visualRoot.localScale.x), visualRoot.localScale.y, 1f);
            _groundY = transform.position.y;
            _currentActiveGrip = idleGrip;
        }

        public void SetGroundReferenceY(float groundY) => _groundY = groundY;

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
            ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip, force: true);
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

        public void SetWeaponSprite(Sprite sprite, float scale = 0.72f, float restAngleDeg = 48f)
        {
            SetWeaponContext(_heroId, _weaponId, sprite, scale, restAngleDeg, Vector2.zero);
        }

        public void SetWeaponContext(HeroId hero, WeaponId weapon, Sprite sprite, float scale, float restAngleDeg, Vector2 gripOffset)
        {
            _heroId = hero;
            _weaponId = weapon;
            _assignedWeaponSprite = sprite;
            _assignedWeaponScale = scale;
            _restWeaponAngle = restAngleDeg;
            _weaponGripOffset = gripOffset;
            RefreshWeaponVisibility();
        }

        private void RefreshWeaponVisibility()
        {
            bool showWeapon = !IsAlternateFormActive && _assignedWeaponSprite != null;
            if (weaponRenderer != null)
            {
                weaponRenderer.sprite = showWeapon ? _assignedWeaponSprite : null;
                weaponRenderer.enabled = showWeapon;
            }
            if (fingerOverlayRenderer != null)
                fingerOverlayRenderer.enabled = showWeapon && fingerOverlayRenderer.sprite != null;
            if (weaponPivot != null)
                weaponPivot.localScale = Vector3.one * _assignedWeaponScale;
        }

        private Sprite ActiveIdle => (IsAlternateFormActive && altIdleSprite != null) ? altIdleSprite : idleSprite;
        private Sprite ActiveAttack => (IsAlternateFormActive && altAttackSprite != null) ? altAttackSprite : (attackSprite != null ? attackSprite : idleSprite);
        private Sprite ActiveAttack2 => (IsAlternateFormActive && altAttack2Sprite != null) ? altAttack2Sprite : (attack2Sprite != null ? attack2Sprite : ActiveAttack);
        private Sprite ActiveHurt => (IsAlternateFormActive && altHurtSprite != null) ? altHurtSprite : (hurtSprite != null ? hurtSprite : idleSprite);
        private Sprite ActiveRun(int i)
        {
            if (IsAlternateFormActive && altRunFrames != null && i < altRunFrames.Length && altRunFrames[i] != null)
                return altRunFrames[i];
            if (runFrames != null && i < runFrames.Length && runFrames[i] != null)
                return runFrames[i];
            return ActiveIdle;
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
            ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip);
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
                ApplyFrame(ActiveAttack2, IsAlternateFormActive ? null : attack2FingerSprite, attack2Grip);
            else
                ApplyFrame(ActiveAttack, IsAlternateFormActive ? null : attackFingerSprite, attackGrip);
        }

        public void PlayHurtPose(float lockSeconds)
        {
            CurrentPose = PoseState.Hurt;
            _poseLockTimer = lockSeconds;
            TriggerFlash(new Color(1f, 0.45f, 0.42f, 1f), 0.14f);
            ApplyFrame(ActiveHurt, IsAlternateFormActive ? null : hurtFingerSprite, hurtGrip);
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
                    ApplyFrame(ActiveRun(0), airFng, airGrp);
                }
                else if (isDashing)
                {
                    // Hold ONE crisp lunge pose during Dash — NEVER strobe run frames at 30+ FPS!
                    CurrentPose = PoseState.Run;
                    Sprite dFng = (!IsAlternateFormActive && runFingerSprites != null && runFingerSprites.Length > 0) ? runFingerSprites[0] : null;
                    Vector2 dGrp = (runGrips != null && runGrips.Length > 0) ? runGrips[0] : idleGrip;
                    ApplyFrame(ActiveRun(0), dFng, dGrp);
                }
                else if (absSpeed > 0.35f)
                {
                    float rate = Mathf.Clamp(absSpeed * strideRateMultiplier, 4.8f, 9.2f);
                    _stridePhase += rate * dt;
                    int frameIdx = Mathf.FloorToInt(_stridePhase) % 4;
                    CurrentPose = PoseState.Run;
                    Sprite rFng = (!IsAlternateFormActive && runFingerSprites != null && frameIdx < runFingerSprites.Length) ? runFingerSprites[frameIdx] : null;
                    Vector2 rGrp = (runGrips != null && frameIdx < runGrips.Length) ? runGrips[frameIdx] : idleGrip;
                    ApplyFrame(ActiveRun(frameIdx), rFng, rGrp);
                }
                else
                {
                    CurrentPose = PoseState.Idle;
                    _stridePhase = 0f;
                    ApplyFrame(ActiveIdle, ActiveIdleFinger, idleGrip);
                }
            }

            if (visualRoot != null)
            {
                float sx = _baseScale.x * (IsAlternateFormActive ? 1.06f : 1f);
                float sy = _baseScale.y * (IsAlternateFormActive ? 1.05f : 1f);
                Vector3 localPos = Vector3.zero;
                float bodyTiltDeg = 0f;

                if (_anticipationTimer > 0f)
                {
                    _anticipationTimer -= dt;
                    float wt = 1f - Mathf.Clamp01(_anticipationTimer / _anticipationDuration);
                    bodyTiltDeg = Mathf.Lerp(0f, -8f, Ease.OutCubic(wt)) * -Facing;
                    sx *= Mathf.Lerp(1f, 0.94f, wt);
                    sy *= Mathf.Lerp(1f, 1.05f, wt);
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

                visualRoot.localPosition = localPos;
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, bodyTiltDeg);
                visualRoot.localScale = new Vector3(sx * Facing, sy, 1f);
            }

            // Weapon grip placement & weapon-specific carry/swing kinematics!
            if (weaponPivot != null)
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
                float heightAboveGround = Mathf.Max(0f, transform.position.y - _groundY);
                float shrink = Mathf.Clamp(1f - heightAboveGround * 0.16f, 0.42f, 1f);
                shadowTransform.position = new Vector3(transform.position.x, _groundY + 0.04f, 0f);
                shadowTransform.localScale = new Vector3(1.15f * shrink, 0.85f * shrink, 1f);
            }
        }

        private void ApplyFrame(Sprite bodySpr, Sprite fingerSpr, Vector2 gripLocal, bool force = false)
        {
            if (bodyRenderer != null && bodySpr != null && (force || bodyRenderer.sprite != bodySpr))
                bodyRenderer.sprite = bodySpr;

            if (fingerOverlayRenderer != null)
            {
                fingerOverlayRenderer.sprite = fingerSpr;
                fingerOverlayRenderer.enabled = !IsAlternateFormActive && fingerSpr != null && weaponRenderer != null && weaponRenderer.enabled;
            }

            _currentActiveGrip = gripLocal;
        }
    }
}
