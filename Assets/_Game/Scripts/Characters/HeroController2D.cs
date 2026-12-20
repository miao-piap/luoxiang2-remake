using System;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Crisp 2D side-scroller hero locomotion & physics motor:
    /// - Drives 4-phase distance-synced stride animation (zero sliding!).
    /// - Supports Xia's air-combo hang, slide-charge impulses, backflip recoil, and Luo's Air Meteor Slam Dive!
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class HeroController2D : MonoBehaviour
    {
        public HeroId heroId = HeroId.Luo;
        public CharacterAnimator2D anim;

        [Header("Movement Tuning")]
        public float moveSpeed = 5.8f;
        public float jumpVelocity = 12.4f;
        public float doubleJumpMultiplier = 0.88f;
        public float dashSpeed = 14.8f;
        public float dashDuration = 0.20f;
        public float slamDiveSpeed = 19.5f;

        public bool IsGrounded { get; private set; }
        public bool IsCombatMovementLocked { get; private set; }
        public bool IsDashing => _dashTimer > 0f;
        public bool IsSlamDiving { get; private set; }
        public int DashCharges { get; private set; } = 2;
        public int MaxDashCharges => 2;
        public int Facing => anim != null ? anim.Facing : 1;
        public int SlamCount { get; private set; }

        public event Action<HeroController2D, Vector3> OnMeteorSlamLanded;

        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private int _airJumpsRemaining = 1;
        private float _dashTimer;
        private float _dashRechargeTimer;
        private int _dashDir = 1;
        private float _airHangTimer;
        private float _lungeOverrideTimer;
        private bool _wasGroundedLastFrame = true;
        private float _stageMinX = -2f;
        private float _stageMaxX = 68f;
        private float _streetFloorY = -3.25f;
        private int _groundLayerMask;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.freezeRotation = true;
            _rb.gravityScale = 3.1f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _groundLayerMask = LayerMask.GetMask("Default");
        }

        public void SetCombatMovementLock(bool locked) => IsCombatMovementLocked = locked;

        public void ConfigureBounds(float minX, float maxX, float floorY)
        {
            _stageMinX = minX;
            _stageMaxX = maxX;
            _streetFloorY = floorY;
            if (anim != null) anim.SetGroundReferenceY(floorY);
        }

        public void TickActiveHero(InputIntentSource input, float dt)
        {
            UpdateGroundCheck();
            if (!_wasGroundedLastFrame && IsGrounded)
            {
                anim?.TriggerLandingSquash(0.10f);
                GameFeelDirector.Instance?.EmitDustPuff(transform.position, 5);
            }
            _wasGroundedLastFrame = IsGrounded;

            if (DashCharges < MaxDashCharges)
            {
                _dashRechargeTimer += dt;
                if (_dashRechargeTimer >= 0.72f)
                {
                    _dashRechargeTimer = 0f;
                    DashCharges++;
                }
            }

            if (IsGrounded)
            {
                _coyoteTimer = 0.11f;
                _airJumpsRemaining = 1;
                if (IsSlamDiving)
                {
                    IsSlamDiving = false;
                    SlamCount++;
                    OnMeteorSlamLanded?.Invoke(this, transform.position);
                }
            }
            else
            {
                _coyoteTimer -= dt;
            }

            if (input != null && input.JumpPressed)
                _jumpBufferTimer = 0.13f;
            else
                _jumpBufferTimer -= dt;

            // Dash Dodge (cleanly cancels combat movement lock!)
            if (input != null && input.DashPressed && DashCharges > 0 && !IsDashing)
            {
                DashCharges--;
                _dashRechargeTimer = 0f;
                IsCombatMovementLocked = false;
                _dashDir = Mathf.Abs(input.MoveX) > 0.1f ? (input.MoveX > 0f ? 1 : -1) : Facing;
                anim?.SetFacing(_dashDir);
                _dashTimer = dashDuration;
                _lungeOverrideTimer = 0f;
                IsSlamDiving = false;
                _airHangTimer = 0f;
                HeroPartyDirector.Instance?.GrantInvulnerability(0.24f);
                AudioDirector.Instance?.Play(SfxId.Dash);
                GameFeelDirector.Instance?.EmitDustPuff(transform.position, 4);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.7f, new Color(0.75f, 0.92f, 1f, 0.65f), 1.2f, 0.16f);
            }

            // Luo Xiang Air Down + Attack -> Meteor Slam Dive!
            if (heroId == HeroId.Luo && !IsGrounded && !IsSlamDiving && input != null && input.DownHeld && input.AttackPressed)
            {
                StartMeteorSlamDive();
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                _rb.linearVelocity = new Vector2(_dashDir * dashSpeed, 0f);
                ClampX();
                anim?.TickLocomotion(_rb.linearVelocity.x, moveSpeed, IsGrounded, dt, isDashing: true);
                return;
            }

            if (IsSlamDiving)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.4f, -slamDiveSpeed);
                ClampX();
                anim?.PlayAttackPose(0.15f, useSecondaryPose: true, 85f, -55f);
                anim?.TickLocomotion(0f, moveSpeed, false, dt);
                return;
            }

            // Jump & Double Jump (blocked during Startup/Recovery attack commitment!)
            if (_jumpBufferTimer > 0f && !IsCombatMovementLocked)
            {
                if (_coyoteTimer > 0f)
                {
                    _jumpBufferTimer = 0f;
                    _coyoteTimer = 0f;
                    _lungeOverrideTimer = 0f;
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpVelocity);
                    AudioDirector.Instance?.Play(SfxId.Jump);
                }
                else if (_airJumpsRemaining > 0)
                {
                    _jumpBufferTimer = 0f;
                    _airJumpsRemaining--;
                    _lungeOverrideTimer = 0f;
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpVelocity * doubleJumpMultiplier);
                    AudioDirector.Instance?.Play(SfxId.Jump, 0.12f);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.15f, new Color(0.85f, 0.95f, 1f, 0.7f), 1.1f, 0.16f);
                }
            }

            float moveX = input != null ? input.MoveX : 0f;
            if (!IsCombatMovementLocked && _lungeOverrideTimer <= 0f && Mathf.Abs(moveX) > 0.08f)
                anim?.SetFacing(moveX > 0f ? 1 : -1);

            float newVx;
            if (_lungeOverrideTimer > 0f)
            {
                _lungeOverrideTimer -= dt;
                newVx = Mathf.MoveTowards(_rb.linearVelocity.x, 0f, 32f * dt);
            }
            else
            {
                float cap = IsCombatMovementLocked ? 0.15f : 1f;
                float targetVx = moveX * moveSpeed * cap;
                float accel = IsGrounded ? 58f : 36f;
                newVx = Mathf.MoveTowards(_rb.linearVelocity.x, targetVx, accel * dt);
            }

            float newVy = _rb.linearVelocity.y;
            if (_airHangTimer > 0f)
            {
                _airHangTimer -= dt;
                newVy = Mathf.Max(newVy, -0.85f);
            }
            else if (newVy > 0f && input != null && !input.JumpHeld && _lungeOverrideTimer <= 0f)
            {
                newVy -= 22f * dt;
            }

            _rb.linearVelocity = new Vector2(newVx, newVy);
            ClampX();
            anim?.TickLocomotion(newVx, moveSpeed, IsGrounded, dt, isDashing: false);
        }

        public void StartMeteorSlamDive()
        {
            IsSlamDiving = true;
            _airHangTimer = 0f;
            _rb.linearVelocity = new Vector2(0f, -slamDiveSpeed);
            AudioDirector.Instance?.Play(SfxId.SwingHeavy);
        }

        public void TriggerAirHang(float duration = 0.28f)
        {
            if (!IsGrounded)
                _airHangTimer = Mathf.Max(_airHangTimer, duration);
        }

        public void ApplyCombatLunge(Vector2 velocity, float lockSeconds = 0.18f)
        {
            if (_rb != null)
            {
                _rb.linearVelocity = velocity;
                _lungeOverrideTimer = Mathf.Max(_lungeOverrideTimer, lockSeconds);
            }
        }

        public void ApplyImpulse(Vector2 velocity)
        {
            if (_rb != null)
                _rb.linearVelocity = velocity;
        }

        private void UpdateGroundCheck()
        {
            if (_col == null) return;
            Bounds b = _col.bounds;
            Vector2 boxCenter = new Vector2(b.center.x, b.min.y - 0.05f);
            Vector2 boxSize = new Vector2(b.size.x * 0.82f, 0.12f);

            IsGrounded = false;
            var hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f, _groundLayerMask);
            foreach (var h in hits)
            {
                if (h == null || h == _col || h.isTrigger) continue;
                if (h.GetComponent<EnemyActor2D>() != null || h.GetComponent<HeroController2D>() != null)
                    continue;
                if (_rb.linearVelocity.y <= 0.25f && b.min.y >= h.bounds.max.y - 0.22f)
                {
                    IsGrounded = true;
                    if (anim != null) anim.SetGroundReferenceY(h.bounds.max.y);
                    return;
                }
            }

            if (anim != null) anim.SetGroundReferenceY(_streetFloorY);
        }

        private void ClampX()
        {
            Vector2 p = _rb != null ? _rb.position : (Vector2)transform.position;
            if (p.x < _stageMinX || p.x > _stageMaxX)
            {
                p.x = Mathf.Clamp(p.x, _stageMinX, _stageMaxX);
                if (_rb != null) _rb.position = p;
                else transform.position = new Vector3(p.x, p.y, transform.position.z);
            }
        }
    }
}
