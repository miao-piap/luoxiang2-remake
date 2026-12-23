using System;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// V11 True 2.5D XY-Axis Belt-Scroller Hero Controller:
    /// - Free Up/Down (W/S) & Left/Right (A/D) movement across the wide dusk street lane!
    /// - Combat knockup altitude separated from street ground Y (no player jump; shadow stays pinned).
    /// - Dash along any XY vector.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class HeroController2D : MonoBehaviour
    {
        public HeroId heroId = HeroId.Luo;
        public CharacterAnimator2D anim;

        [Header("Movement Tuning")]
        public float moveSpeed = 5.8f;
        public float verticalLaneRatio = 0.68f;
        public float gravity25D = 34.0f;
        public float dashSpeed = 13.8f;
        public float dashDuration = 0.21f;

        public float Altitude { get; private set; }
        public bool IsGrounded => Altitude <= 0.001f;
        public bool IsCombatMovementLocked { get; private set; }
        public bool IsDashing => _dashTimer > 0f;
        public int DashCharges { get; private set; } = 1;
        public int MaxDashCharges => 1;
        public float DashRechargeDuration => 0.70f;
        public float DashChargeFill01 => DashCharges >= MaxDashCharges ? 1f : Mathf.Clamp01(_dashRechargeTimer / DashRechargeDuration);
        public int Facing => anim != null ? anim.Facing : 1;

        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private float _verticalVel;
        private float _dashTimer;
        private Vector2 _dashStartPos;
        private float _dashRechargeTimer;
        private Vector2 _dashDir = Vector2.right;
        private float _lungeOverrideTimer;
        private Vector2 _lungeVel;
        private bool _wasGroundedLastFrame = true;
        private float _footstepTimer;
        private bool _footstepAlt;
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
            _lungeOverrideTimer = 0f;
            _dashTimer = 0f;
            anim?.SetAltitude(0f);
        }

        public void TickActiveHero(InputIntentSource input, float dt)
        {
            // Integrate combat knockup altitude separately from ground Y lane!
            if (Altitude > 0f || _verticalVel > 0f)
            {
                _verticalVel -= gravity25D * dt;
                Altitude += _verticalVel * dt;
            }

            if (Altitude <= 0f)
            {
                Altitude = 0f;
                _verticalVel = 0f;
                if (!_wasGroundedLastFrame)
                {
                    anim?.TriggerLandingSquash(0.10f);
                    AudioDirector.Instance?.Play(SfxId.Land, 0f, transform.position.x);
                }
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
                _lungeOverrideTimer = 0f;
                HeroPartyDirector.Instance?.GrantInvulnerability(0.36f);
                anim?.TriggerFlash(new Color(0.68f, 0.94f, 1f, 0.72f), 0.22f);
                AudioDirector.Instance?.Play(SfxId.Dash, 0.08f, transform.position.x);
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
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

            if (!IsCombatMovementLocked && _lungeOverrideTimer <= 0f && Mathf.Abs(moveX) > 0.08f)
                anim?.SetFacing(moveX > 0f ? 1 : -1);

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
                Vector2 target = new Vector2(moveX * moveSpeed, moveY * moveSpeed * verticalLaneRatio) * cap;
                float accel = IsGrounded ? 62f : 38f;
                vel = Vector2.MoveTowards(_rb.linearVelocity, target, accel * dt);
            }

            _rb.linearVelocity = vel;
            ClampBounds();
            anim?.TickLocomotion(vel.magnitude, moveSpeed, IsGrounded, dt, isDashing: false, dashProgress01: 0f, verticalVel: _verticalVel);

            // Ailisi: street footsteps while actually running on the ground
            if (IsGrounded && !IsCombatMovementLocked && vel.magnitude > moveSpeed * 0.55f)
            {
                _footstepTimer -= dt;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = 0.34f;
                    _footstepAlt = !_footstepAlt;
                    AudioDirector.Instance?.Play(SfxId.Footstep, _footstepAlt ? 0.06f : -0.04f, transform.position.x);
                }
            }
            else
            {
                _footstepTimer = 0.10f;
            }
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
