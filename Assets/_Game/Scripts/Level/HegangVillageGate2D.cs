using System.Collections;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Chapter 1 Hegang Village locked entrance gate prop.
    /// Blocks forward progress until the mind-controlled Gate Security Guard is defeated.
    /// </summary>
    public sealed class HegangVillageGate2D : MonoBehaviour
    {
        public SpriteRenderer gateRenderer;
        public SpriteRenderer barrierGlowRenderer;

        public bool IsLocked { get; private set; } = true;

        private Vector3 _baseLocalPos;
        private bool _basePosCached;
        private Coroutine _openRoutine;

        private void Awake()
        {
            CacheBasePos();
        }

        private void CacheBasePos()
        {
            if (_basePosCached) return;
            _baseLocalPos = gateRenderer != null ? gateRenderer.transform.localPosition : Vector3.zero;
            _basePosCached = true;
        }

        public void ResetLocked()
        {
            CacheBasePos();
            if (_openRoutine != null)
            {
                StopCoroutine(_openRoutine);
                _openRoutine = null;
            }
            IsLocked = true;
            if (gateRenderer != null)
            {
                gateRenderer.transform.localPosition = _baseLocalPos;
                gateRenderer.color = Color.white;
                gateRenderer.enabled = true;
            }
            if (barrierGlowRenderer != null)
            {
                barrierGlowRenderer.enabled = true;
                barrierGlowRenderer.color = new Color(1f, 0.34f, 0.28f, 0.42f);
            }
        }

        public void UnlockAndOpen(bool silent = false)
        {
            CacheBasePos();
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
                if (gateRenderer != null)
                {
                    gateRenderer.transform.localPosition = _baseLocalPos + new Vector3(0f, 0.55f, 0f);
                    gateRenderer.color = new Color(0.86f, 0.90f, 0.96f, 0.42f);
                }
                return;
            }

            AudioDirector.Instance?.Play(SfxId.DoorOpen, 0.04f);
            GameFeelDirector.Instance?.TriggerShake(0.20f, 0.22f);
            GameFeelDirector.Instance?.SpawnShockwaveRing(
                transform.position + Vector3.up * 1.4f,
                new Color(1f, 0.86f, 0.30f, 0.92f),
                3.4f,
                0.32f);
            _openRoutine = StartCoroutine(OpenAnimateRoutine());
        }

        private IEnumerator OpenAnimateRoutine()
        {
            float t = 0f;
            const float dur = 0.55f;
            Color startCol = gateRenderer != null ? gateRenderer.color : Color.white;
            Color endCol = new Color(0.86f, 0.90f, 0.96f, 0.42f);
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                if (gateRenderer != null)
                {
                    gateRenderer.transform.localPosition = _baseLocalPos + new Vector3(0f, 0.55f * eased, 0f);
                    gateRenderer.color = Color.Lerp(startCol, endCol, eased);
                }
                yield return null;
            }
            _openRoutine = null;
        }

        private void Update()
        {
            if (IsLocked && barrierGlowRenderer != null && barrierGlowRenderer.enabled)
            {
                float a = 0.24f + 0.16f * Mathf.Sin(Time.time * 3.8f);
                barrierGlowRenderer.color = new Color(1f, 0.34f, 0.24f, a);
            }
        }
    }
}
