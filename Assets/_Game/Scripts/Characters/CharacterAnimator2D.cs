using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Drives clean 2D multi-pose comic sprites (Idle, Run, Attack, Hurt) with juicy
    /// squash-and-stretch, run-stride bounce, hit flash, dynamic ground contact shadow,
    /// and a separate hand-mounted WeaponSocket renderer for unlocked weapons.
    /// </summary>
    public sealed class CharacterAnimator2D : MonoBehaviour
    {
        [Header("Pose Sprites (512x512 bottom-aligned)")]
        public Sprite idleSprite;
        public Sprite runSprite;
        public Sprite attackSprite;
        public Sprite hurtSprite;

        [Header("Renderers")]
        public Transform visualRoot;
        public SpriteRenderer bodyRenderer;
        public Transform weaponPivot;
        public SpriteRenderer weaponRenderer;
        public Transform shadowTransform;

        [Header("Socket Offset (Facing Right)")]
        public Vector2 handOffsetIdle = new Vector2(0.56f, 1.38f);
        public Vector2 handOffsetAttack = new Vector2(0.98f, 1.44f);

        public int Facing { get; private set; } = 1;
        public PoseState CurrentPose { get; private set; } = PoseState.Idle;

        private float _runCycle;
        private float _poseLockTimer;
        private float _flashTimer;
        private Color _flashColor = Color.white;
        private float _swingTimer = -1f;
        private float _swingDuration = 0.22f;
        private float _swingStartDeg;
        private float _swingEndDeg;
        private Vector3 _baseScale = Vector3.one;
        private float _groundY;

        private void Awake()
        {
            if (visualRoot != null)
                _baseScale = new Vector3(Mathf.Abs(visualRoot.localScale.x), visualRoot.localScale.y, 1f);
            _groundY = transform.position.y;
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

        public void SetWeaponSprite(Sprite sprite, float scale = 0.62f)
        {
            if (weaponRenderer == null) return;
            weaponRenderer.sprite = sprite;
            weaponRenderer.enabled = sprite != null;
            if (weaponPivot != null)
                weaponPivot.localScale = Vector3.one * scale;
        }

        public void PlayAttackPose(float lockSeconds, float startAngleDeg = 55f, float endAngleDeg = -35f)
        {
            CurrentPose = PoseState.Attack;
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            _swingDuration = Mathf.Max(0.10f, lockSeconds);
            _swingTimer = 0f;
            _swingStartDeg = startAngleDeg;
            _swingEndDeg = endAngleDeg;
            ApplySprite(attackSprite != null ? attackSprite : idleSprite);
        }

        public void PlayHurtPose(float lockSeconds)
        {
            CurrentPose = PoseState.Hurt;
            _poseLockTimer = lockSeconds;
            TriggerFlash(new Color(1f, 0.45f, 0.42f, 1f), 0.14f);
            ApplySprite(hurtSprite != null ? hurtSprite : idleSprite);
        }

        public void TriggerFlash(Color tint, float duration = 0.10f)
        {
            _flashColor = tint;
            _flashTimer = duration;
            if (bodyRenderer != null) bodyRenderer.color = tint;
        }

        public void TickLocomotion(float speed01, bool grounded, float dt)
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && bodyRenderer != null)
                    bodyRenderer.color = Color.white;
            }

            if (_poseLockTimer > 0f)
            {
                _poseLockTimer -= dt;
            }
            else
            {
                if (!grounded)
                {
                    CurrentPose = PoseState.Run;
                    ApplySprite(runSprite != null ? runSprite : idleSprite);
                }
                else if (speed01 > 0.12f)
                {
                    _runCycle += dt * (7.5f + speed01 * 4.5f);
                    // Alternate stride between Run and Idle for lively 2-beat comic run cadence
                    bool strideFrame = Mathf.Sin(_runCycle) > -0.25f;
                    CurrentPose = PoseState.Run;
                    ApplySprite(strideFrame && runSprite != null ? runSprite : idleSprite);
                }
                else
                {
                    CurrentPose = PoseState.Idle;
                    ApplySprite(idleSprite);
                }
            }

            // Procedural squash/stretch & breathing bob
            if (visualRoot != null)
            {
                float sx = _baseScale.x;
                float sy = _baseScale.y;
                float bobY = 0f;

                if (CurrentPose == PoseState.Attack)
                {
                    sx *= 1.06f;
                    sy *= 0.96f;
                }
                else if (CurrentPose == PoseState.Hurt)
                {
                    sx *= 0.94f;
                    sy *= 1.05f;
                }
                else if (CurrentPose == PoseState.Run && grounded)
                {
                    bobY = Mathf.Abs(Mathf.Sin(_runCycle)) * 0.07f;
                    sy *= 1f + Mathf.Sin(_runCycle * 2f) * 0.025f;
                }
                else
                {
                    float breath = Mathf.Sin(Time.time * 3.2f) * 0.015f;
                    sy *= 1f + breath;
                    sx *= 1f - breath * 0.5f;
                }

                visualRoot.localPosition = new Vector3(0f, bobY, 0f);
                visualRoot.localScale = new Vector3(sx * Facing, sy, 1f);
            }

            // Weapon hand socket placement & swing arc
            if (weaponPivot != null)
            {
                if (_swingTimer >= 0f)
                {
                    _swingTimer += dt;
                    float t = Mathf.Clamp01(_swingTimer / _swingDuration);
                    float eased = 1f - (1f - t) * (1f - t);
                    float ang = Mathf.Lerp(_swingStartDeg, _swingEndDeg, eased);
                    weaponPivot.localPosition = Vector2.Lerp(handOffsetIdle, handOffsetAttack, Mathf.Sin(t * Mathf.PI));
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, ang);
                    if (t >= 1f) _swingTimer = -1f;
                }
                else
                {
                    weaponPivot.localPosition = handOffsetIdle;
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, 18f);
                }
            }

            // Contact shadow stays planted on ground below feet and shrinks gently when airborne
            if (shadowTransform != null)
            {
                float heightAboveGround = Mathf.Max(0f, transform.position.y - _groundY);
                float shrink = Mathf.Clamp(1f - heightAboveGround * 0.16f, 0.42f, 1f);
                shadowTransform.position = new Vector3(transform.position.x, _groundY + 0.04f, 0f);
                shadowTransform.localScale = new Vector3(1.15f * shrink, 0.85f * shrink, 1f);
            }
        }

        private void ApplySprite(Sprite spr)
        {
            if (bodyRenderer != null && spr != null && bodyRenderer.sprite != spr)
                bodyRenderer.sprite = spr;
        }
    }
}
