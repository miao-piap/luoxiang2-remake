using System.Collections;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Authentic Chinese residential compound entrance gate (小区大门):
    /// Stainless-steel electric retractable gate (电动伸缩门) + yellow-black barrier arm (道闸起落杆).
    /// Unlocks & animates open smoothly once the mind-controlled Security Guard Grandpa is subdued.
    /// </summary>
    public sealed class HegangVillageGate2D : MonoBehaviour
    {
        public SpriteRenderer gateRenderer;
        public Transform retractableGatePivot;
        public Transform barrierArmPivot;
        public SpriteRenderer barrierGlowRenderer;

        public bool IsLocked { get; private set; } = true;

        private Vector3 _baseGateScale = Vector3.one;
        private bool _cached;
        private Coroutine _openRoutine;

        private void Awake()
        {
            CacheDefaults();
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            if (retractableGatePivot != null)
                _baseGateScale = retractableGatePivot.localScale;
            else if (gateRenderer != null)
                _baseGateScale = gateRenderer.transform.localScale;
            _cached = true;
        }

        public void ResetLocked()
        {
            CacheDefaults();
            if (_openRoutine != null)
            {
                StopCoroutine(_openRoutine);
                _openRoutine = null;
            }
            IsLocked = true;
            if (retractableGatePivot != null)
                retractableGatePivot.localScale = _baseGateScale;
            if (barrierArmPivot != null)
                barrierArmPivot.localRotation = Quaternion.identity;
            if (gateRenderer != null)
            {
                gateRenderer.color = Color.white;
                gateRenderer.enabled = true;
            }
            if (barrierGlowRenderer != null)
            {
                barrierGlowRenderer.enabled = true;
                barrierGlowRenderer.color = new Color(1f, 0.34f, 0.24f, 0.36f);
            }
        }

        public void UnlockAndOpen(bool silent = false)
        {
            CacheDefaults();
            if (!IsLocked && silent) return;
            IsLocked = false;
            if (barrierGlowRenderer != null)
                barrierGlowRenderer.enabled = false;

            if (_openRoutine != null)
            {
                StopCoroutine(_openRoutine);
                _openRoutine = null;
            }

            if (silent)
            {
                if (retractableGatePivot != null)
                    retractableGatePivot.localScale = new Vector3(_baseGateScale.x * 0.14f, _baseGateScale.y, _baseGateScale.z);
                if (barrierArmPivot != null)
                    barrierArmPivot.localRotation = Quaternion.Euler(0f, 0f, -82f);
                return;
            }

            AudioDirector.Instance?.Play(SfxId.DoorOpen, 0.04f);
            GameFeelDirector.Instance?.TriggerShake(0.18f, 0.20f);
            GameFeelDirector.Instance?.SpawnShockwaveRing(
                transform.position + Vector3.up * 1.1f,
                new Color(1f, 0.86f, 0.30f, 0.88f),
                3.2f,
                0.30f);
            _openRoutine = StartCoroutine(OpenAnimateRoutine());
        }

        private IEnumerator OpenAnimateRoutine()
        {
            float t = 0f;
            const float dur = 0.65f;
            Vector3 startScale = retractableGatePivot != null ? retractableGatePivot.localScale : _baseGateScale;
            Vector3 endScale = new Vector3(_baseGateScale.x * 0.14f, _baseGateScale.y, _baseGateScale.z);
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                if (retractableGatePivot != null)
                    retractableGatePivot.localScale = Vector3.Lerp(startScale, endScale, eased);
                if (barrierArmPivot != null)
                    barrierArmPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -82f, eased));
                yield return null;
            }
            _openRoutine = null;
        }

        private void Update()
        {
            if (IsLocked && barrierGlowRenderer != null && barrierGlowRenderer.enabled)
            {
                float a = 0.20f + 0.14f * Mathf.Sin(Time.time * 3.8f);
                barrierGlowRenderer.color = new Color(1f, 0.30f, 0.20f, a);
            }
        }
    }
}
