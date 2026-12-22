using System;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// V11 True 2.5D XY-Axis Belt-Scroller Hero Controller:
    /// - Free Up/Down (W/S) & Left/Right (A/D) movement across the wide dusk street lane!
    /// - Dedicated Jump Altitude separated cleanly from street ground Y (keeps contact shadow pinned!).
    /// - Smooth chili-oil puddle slow debuff + Dash along any XY vector + Air Meteor Slam Dive!
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class HeroController2D : MonoBehaviour
    {
        public HeroId heroId = HeroId.Luo;
        public CharacterAnimator2D anim;

        [Header("Movement Tuning")]
        public float moveSpeed = 5.8f;
        public float verticalLaneRatio = 0.68f;
        public float jumpVelocity = 12.6f;
        public float doubleJumpMultiplier = 0.88f;
        public float gravity25D = 34.0f;
        public float dashSpeed = 13.8f;
        public float dashDuration = 0.21f;
        public float slamDiveSpeed = 20.5f;

        public float Altitude { get; private set; }
        public bool IsGrounded => Altitude <= 0.001f;
        public bool IsCombatMovementLocked { get; private set; }
        public bool IsDashing => _dashTimer > 0f;
        public bool IsSlamDiving { get; private set; }
        public int DashCharges { get; private set; } = 1;
        public int MaxDashCharges => 1;
        public float DashRechargeDuration => 0.70f;
        public float DashChargeFill01 => DashCharges >= MaxDashCharges ? 1f : Mathf.Clamp01(_dashRechargeTimer / DashRechargeDuration);
        public int Facing => anim != null ? anim.Facing : 1;
        public int SlamCount { get; private set; }

        public event Action<HeroController2D, Vector3> OnMeteorSlamLanded;

        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private float _verticalVel;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private int _airJumpsRemaining = 1;
        private float _dashTimer;
        private Vector2 _dashStartPos;
        private float _dodgeAfterimageTimer;
        private int _dodgeAfterimagesSpawned;
        private float _dashRechargeTimer;
        private Vector2 _dashDir = Vector2.right;
        private float _airHangTimer;
        private float _lungeOverrideTimer;
        private float _slowTimer;
        private Vector2 _lungeVel;
        private bool _wasGroundedLastFrame = true;
        private float _stageMinX = 0f;
        private float _stageMaxX = StreetBounds.WorldLength;
        private float _laneMinY = StreetBounds.LaneMinY;
        private float _laneMaxY = StreetBounds.LaneMaxY;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.freezeRotation = true;
            _rb.gravityScale = 0f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (_col != null) _col.isTrigger = true;
        }

        public void SetCombatMovementLock(bool locked) => IsCombatMovementLocked = locked;

        public void ApplySlow(float duration) => _slowTimer = Mathf.Max(_slowTimer, duration);

        public void ResetDashCharges()
        {
            DashCharges = MaxDashCharges;
            _dashRechargeTimer = 0f;
        }

        public void StopMotionInstant()
        {
            _dashTimer = 0f;
            _lungeOverrideTimer = 0f;
            _lungeVel = Vector2.zero;
            IsCombatMovementLocked = false;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        public void ConfigureBounds(float minX, float maxX, float floorY)
        {
            _stageMinX = minX;
            _stageMaxX = maxX;
            _laneMinY = StreetBounds.LaneMinY;
            _laneMaxY = StreetBounds.LaneMaxY;
            if (anim != null) anim.SetGroundReferenceY(floorY);
        }

        public void TeleportTo(Vector3 worldPos)
        {
            Vector2 p = new Vector2(
                Mathf.Clamp(worldPos.x, _stageMinX, _stageMaxX),
                Mathf.Clamp(worldPos.y, _laneMinY, _laneMaxY));
            transform.position = new Vector3(p.x, p.y, 0f);
            if (_rb != null)
            {
                _rb.position = p;
                _rb.linearVelocity = Vector2.zero;
            }
            Altitude = 0f;
            _verticalVel = 0f;
            IsSlamDiving = false;
            _lungeOverrideTimer = 0f;
            _dashTimer = 0f;
            anim?.SetAltitude(0f);
        }

        public void TickActiveHero(InputIntentSource input, float dt)
        {
            if (_slowTimer > 0f) _slowTimer -= dt;

            // Integrate jump/air altitude separately from ground Y lane!
            if (IsSlamDiving)
            {
                _verticalVel = -slamDiveSpeed;
                Altitude += _verticalVel * dt;
            }
            else if (Altitude > 0f || _verticalVel > 0f)
            {
                if (_airHangTimer > 0f)
                {
                    _airHangTimer -= dt;
                    _verticalVel = Mathf.Max(_verticalVel, -0.8f);
                }
                else
                {
                    float g = gravity25D;
                    if (_verticalVel > 0f && input != null && !input.JumpHeld && _lungeOverrideTimer <= 0f)
                        g *= 1.55f;
                    _verticalVel -= g * dt;
                }
                Altitude += _verticalVel * dt;
            }

            if (Altitude <= 0f)
            {
                Altitude = 0f;
                _verticalVel = 0f;
                if (!_wasGroundedLastFrame)
                {
                    anim?.TriggerLandingSquash(0.10f);
                    GameFeelDirector.Instance?.EmitDustPuff(transform.position, 4);
                    AudioDirector.Instance?.Play(SfxId.Land, 0f, transform.position.x);
                }
                if (IsSlamDiving)
                {
                    IsSlamDiving = false;
                    SlamCount++;
                    OnMeteorSlamLanded?.Invoke(this, transform.position);
                }
                _coyoteTimer = 0.11f;
                _airJumpsRemaining = 1;
            }
            else
            {
                _coyoteTimer -= dt;
            }
            _wasGroundedLastFrame = IsGrounded;
            anim?.SetAltitude(Altitude);

            if (DashCharges < MaxDashCharges)
            {
                _dashRechargeTimer += dt;
                if (_dashRechargeTimer >= DashRechargeDuration)
                {
                    _dashRechargeTimer = 0f;
                    DashCharges++;
                }
            }

            if (input != null && input.JumpPressed)
                _jumpBufferTimer = 0.13f;
            else
                _jumpBufferTimer -= dt;

            float moveX = input != null ? input.MoveX : 0f;
            float moveY = input != null ? input.MoveY : 0f;

            // V16 Balanced Responsive Dodge (1 charge, ~2.9u burst, 0.36s i-frames, 0.70s CD; locked until combat tutorial!)
            bool canDodge = HeroPartyDirector.Instance == null || HeroPartyDirector.Instance.AttackAndDodgeUnlocked;
            if (canDodge && input != null && input.DashPressed && DashCharges > 0 && !IsDashing)
            {
                DashCharges--;
                _dashRechargeTimer = 0f;
                IsCombatMovementLocked = false;
                Vector2 raw = new Vector2(moveX, moveY * verticalLaneRatio);
                _dashDir = raw.sqrMagnitude > 0.04f ? raw.normalized : new Vector2(Facing, 0f);
                if (Mathf.Abs(_dashDir.x) > 0.1f) anim?.SetFacing(_dashDir.x > 0f ? 1 : -1);
                _dashTimer = dashDuration;
                _dashStartPos = transform.position;
                _dodgeAfterimagesSpawned = 0;
                _lungeOverrideTimer = 0f;
                IsSlamDiving = false;
                _airHangTimer = 0f;
                HeroPartyDirector.Instance?.GrantInvulnerability(0.36f);
                anim?.TriggerFlash(new Color(0.68f, 0.94f, 1f, 0.72f), 0.22f);
                AudioDirector.Instance?.Play(SfxId.Dash, 0.08f, transform.position.x);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.55f, new Color(0.55f, 0.92f, 1f, 0.65f), 1.35f, 0.16f);
                GameFeelDirector.Instance?.EmitDustPuff(transform.position, 6);
                _dodgeAfterimageTimer = 0.0f;
                SpawnDodgeAfterimage();
            }

            // Air Meteor Slam Dive disabled in V15

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                _dodgeAfterimageTimer += dt;
                if (_dodgeAfterimagesSpawned < 2 && _dodgeAfterimageTimer >= 0.075f)
                {
                    _dodgeAfterimageTimer = 0f;
                    SpawnDodgeAfterimage();
                }
                float maxDist = dashSpeed * dashDuration;
                float traveled = Vector2.Distance(_rb.position, _dashStartPos);
                if (traveled >= maxDist - 0.05f || _dashTimer <= 0f)
                {
                    // Cap exact dodge distance cleanly even if a frame hitch occurred mid-dodge!
                    Vector2 clampedEnd = _dashStartPos + _dashDir * Mathf.Min(traveled, maxDist);
                    _rb.position = clampedEnd;
                    transform.position = new Vector3(clampedEnd.x, clampedEnd.y, 0f);
                    _rb.linearVelocity = Vector2.zero;
                    _dashTimer = 0f;
                    ClampBounds();
                }
                else
                {
                    Vector2 dv = _dashDir * dashSpeed;
                    _rb.linearVelocity = dv;
                    ClampBounds();
                }
                float dashProg = 1f - Mathf.Clamp01(_dashTimer / Mathf.Max(0.01f, dashDuration));
                anim?.TickLocomotion(_rb.linearVelocity.magnitude, moveSpeed, IsGrounded, dt, isDashing: true, dashProgress01: dashProg, verticalVel: _verticalVel);
                return;
            }

            if (IsSlamDiving)
            {
                _rb.linearVelocity = Vector2.zero;
                ClampBounds();
                anim?.PlayAttackPose(0.15f, useSecondaryPose: true, 85f, -55f);
                anim?.TickLocomotion(0f, moveSpeed, false, dt, isDashing: false, dashProgress01: 0f, verticalVel: _verticalVel);
                return;
            }

            // Jump & Double Jump (Space only!)
            if (_jumpBufferTimer > 0f && !IsCombatMovementLocked)
            {
                if (_coyoteTimer > 0f)
                {
                    _jumpBufferTimer = 0f;
                    _coyoteTimer = 0f;
                    _lungeOverrideTimer = 0f;
                    _verticalVel = jumpVelocity;
                    Altitude = Mathf.Max(Altitude, 0.02f);
                    AudioDirector.Instance?.Play(SfxId.Jump);
                }
                else if (_airJumpsRemaining > 0)
                {
                    _jumpBufferTimer = 0f;
                    _airJumpsRemaining--;
                    _lungeOverrideTimer = 0f;
                    _verticalVel = jumpVelocity * doubleJumpMultiplier;
                    AudioDirector.Instance?.Play(SfxId.Jump, 0.12f);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * (Altitude + 0.1f), new Color(0.85f, 0.95f, 1f, 0.55f), 1.0f, 0.15f);
                }
            }

            if (!IsCombatMovementLocked && _lungeOverrideTimer <= 0f && Mathf.Abs(moveX) > 0.08f)
                anim?.SetFacing(moveX > 0f ? 1 : -1);

            float slowMul = _slowTimer > 0f ? 0.55f : 1f;
            Vector2 vel;
            if (_lungeOverrideTimer > 0f)
            {
                _lungeOverrideTimer -= dt;
                _lungeVel = Vector2.MoveTowards(_lungeVel, Vector2.zero, 30f * dt);
                vel = _lungeVel;
            }
            else
            {
                float cap = IsCombatMovementLocked ? 0.15f : 1f;
                Vector2 target = new Vector2(moveX * moveSpeed, moveY * moveSpeed * verticalLaneRatio) * (cap * slowMul);
                float accel = IsGrounded ? 62f : 38f;
                vel = Vector2.MoveTowards(_rb.linearVelocity, target, accel * dt);
            }

            _rb.linearVelocity = vel;
            ClampBounds();
            anim?.TickLocomotion(vel.magnitude, moveSpeed, IsGrounded, dt, isDashing: false, dashProgress01: 0f, verticalVel: _verticalVel);
        }

        private void SpawnDodgeAfterimage()
        {
            if (anim == null || anim.bodyRenderer == null) return;
            Color tint = heroId == HeroId.Luo
                ? new Color(0.95f, 0.76f, 0.26f, 0.62f)
                : (heroId == HeroId.Zhuo
                    ? new Color(1.0f, 0.26f, 0.34f, 0.65f)
                    : new Color(0.34f, 0.88f, 1.0f, 0.62f));
            GameFeelDirector.Instance?.SpawnAfterimage(anim.bodyRenderer, tint, 0.24f);
            _dodgeAfterimagesSpawned++;
        }

        public void StartMeteorSlamDive()
        {
            IsSlamDiving = true;
            _airHangTimer = 0f;
            _verticalVel = -slamDiveSpeed;
            AudioDirector.Instance?.Play(SfxId.SwingHeavy);
        }

        public void TriggerAirHang(float duration = 0.28f)
        {
            if (!IsGrounded)
                _airHangTimer = Mathf.Max(_airHangTimer, duration);
        }

        public void ApplyCombatLunge(Vector2 velocity, float lockSeconds = 0.18f)
        {
            _lungeVel = new Vector2(velocity.x, 0f);
            if (velocity.y > 0.2f)
            {
                _verticalVel = Mathf.Max(_verticalVel, velocity.y);
                Altitude = Mathf.Max(Altitude, 0.02f);
            }
            _lungeOverrideTimer = Mathf.Max(_lungeOverrideTimer, lockSeconds);
        }

        public void ApplyImpulse(Vector2 velocity)
        {
            _lungeVel = new Vector2(velocity.x, 0f);
            if (velocity.y > 0.2f)
            {
                _verticalVel = Mathf.Max(_verticalVel, velocity.y);
                Altitude = Mathf.Max(Altitude, 0.02f);
            }
            _lungeOverrideTimer = Mathf.Max(_lungeOverrideTimer, 0.16f);
        }

        private void ClampBounds()
        {
            Vector2 p = _rb != null ? _rb.position : (Vector2)transform.position;
            float cx = Mathf.Clamp(p.x, _stageMinX, _stageMaxX);
            float cy = Mathf.Clamp(p.y, _laneMinY, _laneMaxY);
            bool hitX = !Mathf.Approximately(cx, p.x);
            bool hitY = !Mathf.Approximately(cy, p.y);
            if (hitX || hitY)
            {
                p = new Vector2(cx, cy);
                if (_rb != null)
                {
                    _rb.position = p;
                    Vector2 v = _rb.linearVelocity;
                    if (hitX) v.x = 0f;
                    if (hitY) v.y = 0f;
                    _rb.linearVelocity = v;
                }
                transform.position = new Vector3(p.x, p.y, 0f);
            }
        }
    }
}
