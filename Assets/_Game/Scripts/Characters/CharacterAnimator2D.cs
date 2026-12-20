using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// True multi-frame 2D character animator + Per-Frame Hand Grip Socket + Finger-Over-Handle Mask!
    /// - Cycles 4 distinct stride frames [run0 -> run1 -> run2 -> run3] synced to horizontal distance covered (zero ice-skating!).
    /// - Snaps weapon handle pivot to the exact per-frame palm coordinate AND renders the front fingers ON TOP of the handle!
    /// </summary>
    public sealed class CharacterAnimator2D : MonoBehaviour
    {
        [Header("8-Frame Pose Set (512x512 bottom-aligned)")]
        public Sprite idleSprite;
        public Sprite[] runFrames; // 4-phase alternating stride cycle!
        public Sprite attackSprite;
        public Sprite attack2Sprite;
        public Sprite hurtSprite;

        [Header("Finger-Over-Handle Overlays (Matches 8 Poses)")]
        public Sprite idleFingerSprite;
        public Sprite[] runFingerSprites;
        public Sprite attackFingerSprite;
        public Sprite attack2FingerSprite;
        public Sprite hurtFingerSprite;

        [Header("Exact Per-Frame Hand Grip Coordinates (Local Units from Foot Pivot)")]
        public Vector2 idleGrip = new Vector2(0.35f, 1.35f);
        public Vector2[] runGrips = new Vector2[4];
        public Vector2 attackGrip = new Vector2(0.85f, 1.42f);
        public Vector2 attack2Grip = new Vector2(0.75f, 1.25f);
        public Vector2 hurtGrip = new Vector2(0.30f, 1.35f);

        [Header("Renderers")]
        public Transform visualRoot;
        public SpriteRenderer bodyRenderer;
        public SpriteRenderer fingerOverlayRenderer; // Renders ABOVE weaponRenderer so fingers wrap over handle!
        public Transform weaponPivot;
        public SpriteRenderer weaponRenderer;
        public Transform shadowTransform;

        public int Facing { get; private set; } = 1;
        public PoseState CurrentPose { get; private set; } = PoseState.Idle;

        private float _stridePhase;
        private float _poseLockTimer;
        private float _flashTimer;
        private float _swingTimer = -1f;
        private float _swingDuration = 0.22f;
        private float _swingStartDeg;
        private float _swingEndDeg;
        private float _restWeaponAngle = 48f;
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

        public void SetWeaponSprite(Sprite sprite, float scale = 0.72f, float restAngleDeg = 48f)
        {
            _restWeaponAngle = restAngleDeg;
            if (weaponRenderer == null) return;
            weaponRenderer.sprite = sprite;
            weaponRenderer.enabled = sprite != null;
            if (fingerOverlayRenderer != null)
                fingerOverlayRenderer.enabled = sprite != null;
            if (weaponPivot != null)
                weaponPivot.localScale = Vector3.one * scale;
        }

        public void PlayAttackPose(float lockSeconds, bool useSecondaryPose, float startAngleDeg = 65f, float endAngleDeg = -35f)
        {
            CurrentPose = useSecondaryPose ? PoseState.AttackB : PoseState.AttackA;
            _poseLockTimer = Mathf.Max(_poseLockTimer, lockSeconds);
            _swingDuration = Mathf.Max(0.10f, lockSeconds);
            _swingTimer = 0f;
            _swingStartDeg = startAngleDeg;
            _swingEndDeg = endAngleDeg;

            if (useSecondaryPose && attack2Sprite != null)
                ApplyFrame(attack2Sprite, attack2FingerSprite, attack2Grip);
            else
                ApplyFrame(attackSprite != null ? attackSprite : idleSprite, attackFingerSprite, attackGrip);
        }

        public void PlayHurtPose(float lockSeconds)
        {
            CurrentPose = PoseState.Hurt;
            _poseLockTimer = lockSeconds;
            TriggerFlash(new Color(1f, 0.45f, 0.42f, 1f), 0.14f);
            ApplyFrame(hurtSprite != null ? hurtSprite : idleSprite, hurtFingerSprite, hurtGrip);
        }

        public void TriggerFlash(Color tint, float duration = 0.10f)
        {
            _flashTimer = duration;
            if (bodyRenderer != null) bodyRenderer.color = tint;
        }

        public void TickLocomotion(float worldSpeedX, float maxMoveSpeed, bool grounded, float dt)
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && bodyRenderer != null)
                    bodyRenderer.color = Color.white;
            }

            float absSpeed = Mathf.Abs(worldSpeedX);
            float speed01 = Mathf.Clamp01(absSpeed / Mathf.Max(0.1f, maxMoveSpeed));

            if (_poseLockTimer > 0f)
            {
                _poseLockTimer -= dt;
            }
            else
            {
                if (!grounded)
                {
                    CurrentPose = PoseState.Run;
                    Sprite airSpr = (runFrames != null && runFrames.Length > 0 && runFrames[0] != null) ? runFrames[0] : idleSprite;
                    Sprite airFng = (runFingerSprites != null && runFingerSprites.Length > 0) ? runFingerSprites[0] : idleFingerSprite;
                    Vector2 airGrp = (runGrips != null && runGrips.Length > 0) ? runGrips[0] : idleGrip;
                    ApplyFrame(airSpr, airFng, airGrp);
                }
                else if (absSpeed > 0.35f && runFrames != null && runFrames.Length >= 4)
                {
                    // Advance stride strictly proportional to actual distance traveled so feet NEVER slide!
                    _stridePhase += absSpeed * dt * 2.15f;
                    int frameIdx = Mathf.FloorToInt(_stridePhase) % 4;
                    CurrentPose = PoseState.Run;
                    Sprite rSpr = runFrames[frameIdx] != null ? runFrames[frameIdx] : idleSprite;
                    Sprite rFng = (runFingerSprites != null && frameIdx < runFingerSprites.Length) ? runFingerSprites[frameIdx] : null;
                    Vector2 rGrp = (runGrips != null && frameIdx < runGrips.Length) ? runGrips[frameIdx] : idleGrip;
                    ApplyFrame(rSpr, rFng, rGrp);
                }
                else
                {
                    CurrentPose = PoseState.Idle;
                    _stridePhase = 0f;
                    ApplyFrame(idleSprite, idleFingerSprite, idleGrip);
                }
            }

            // Subtle weight squash & breathing without floating feet off the ground
            if (visualRoot != null)
            {
                float sx = _baseScale.x;
                float sy = _baseScale.y;

                if (CurrentPose == PoseState.AttackA || CurrentPose == PoseState.AttackB)
                {
                    sx *= 1.05f;
                    sy *= 0.96f;
                }
                else if (CurrentPose == PoseState.Hurt)
                {
                    sx *= 0.95f;
                    sy *= 1.04f;
                }
                else if (CurrentPose == PoseState.Idle)
                {
                    float breath = Mathf.Sin(Time.time * 3.2f) * 0.012f;
                    sy *= 1f + breath;
                    sx *= 1f - breath * 0.5f;
                }

                visualRoot.localPosition = Vector3.zero;
                visualRoot.localScale = new Vector3(sx * Facing, sy, 1f);
            }

            // Exact Per-Frame Hand Grip Placement & Weapon Swing Rotation around Handle Pivot!
            if (weaponPivot != null)
            {
                weaponPivot.localPosition = _currentActiveGrip;
                if (_swingTimer >= 0f)
                {
                    _swingTimer += dt;
                    float t = Mathf.Clamp01(_swingTimer / _swingDuration);
                    float eased = 1f - (1f - t) * (1f - t);
                    float ang = Mathf.Lerp(_swingStartDeg, _swingEndDeg, eased);
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, ang);
                    if (t >= 1f) _swingTimer = -1f;
                }
                else
                {
                    float runSway = CurrentPose == PoseState.Run ? Mathf.Sin(_stridePhase * Mathf.PI) * 10f : 0f;
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, _restWeaponAngle + runSway);
                }
            }

            // Ground contact shadow
            if (shadowTransform != null)
            {
                float heightAboveGround = Mathf.Max(0f, transform.position.y - _groundY);
                float shrink = Mathf.Clamp(1f - heightAboveGround * 0.16f, 0.42f, 1f);
                shadowTransform.position = new Vector3(transform.position.x, _groundY + 0.04f, 0f);
                shadowTransform.localScale = new Vector3(1.15f * shrink, 0.85f * shrink, 1f);
            }
        }

        private void ApplyFrame(Sprite bodySpr, Sprite fingerSpr, Vector2 gripLocal)
        {
            if (bodyRenderer != null && bodySpr != null && bodyRenderer.sprite != bodySpr)
                bodyRenderer.sprite = bodySpr;

            if (fingerOverlayRenderer != null)
            {
                fingerOverlayRenderer.sprite = fingerSpr;
                fingerOverlayRenderer.enabled = fingerSpr != null && weaponRenderer != null && weaponRenderer.enabled;
            }

            _currentActiveGrip = gripLocal;
        }
    }
}
