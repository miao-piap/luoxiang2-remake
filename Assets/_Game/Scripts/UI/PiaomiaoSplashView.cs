using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// V32 Opening Studio Splash Screen: 「缥缈游戏」(PIAOMIAO GAMES).
    /// Plays smoothly on launch using unscaledTime with mist glow pulse, tap/Space skip after 0.55s,
    /// and seamless fade-out directly into the Title Screen.
    /// </summary>
    public sealed class PiaomiaoSplashView : MonoBehaviour
    {
        public GameObject overlayRoot;
        public CanvasGroup rootCanvasGroup;
        public CanvasGroup logoCanvasGroup;
        public RectTransform logoRect;
        public Image ambientGlowImg;
        public Button skipOverlayButton;
        public Text skipHintText;

        public bool IsPlaying { get; private set; }
        public float Elapsed { get; private set; }

        private Action _onComplete;
        private Coroutine _routine;
        private bool _skipRequested;

        private void Awake()
        {
            if (skipOverlayButton != null)
            {
                skipOverlayButton.onClick.RemoveAllListeners();
                skipOverlayButton.onClick.AddListener(RequestSkip);
            }
        }

        public void PlaySplash(Action onComplete)
        {
            _onComplete = onComplete;
            _skipRequested = false;
            IsPlaying = true;
            Elapsed = 0f;

            if (overlayRoot != null)
            {
                overlayRoot.SetActive(true);
                overlayRoot.transform.SetAsLastSibling();
            }
            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 1f;
                rootCanvasGroup.blocksRaycasts = true;
                rootCanvasGroup.interactable = true;
            }
            if (logoCanvasGroup != null) logoCanvasGroup.alpha = 0f;
            if (logoRect != null) logoRect.localScale = Vector3.one * 0.93f;
            if (skipHintText != null)
            {
                skipHintText.text = Loc.IsTouchPromptMode ? "点击跳过" : "点击 / 空格 跳过";
                Color hc = skipHintText.color;
                hc.a = 0f;
                skipHintText.color = hc;
            }
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;

            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(RunSplashRoutine());
        }

        public void RequestSkip()
        {
            if (IsPlaying && Elapsed >= 0.55f)
                _skipRequested = true;
        }

        public void SkipInstantForTest()
        {
            if (!IsPlaying) return;
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            FinishSplash();
        }

        private void Update()
        {
            if (!IsPlaying) return;
            var input = InputIntentSource.Instance;
            if (Elapsed >= 0.55f && input != null && (input.RawCutsceneAdvancePressed || input.RawCutsceneSkipPressed))
                _skipRequested = true;
        }

        private IEnumerator RunSplashRoutine()
        {
            while (!UnityEngine.Rendering.SplashScreen.isFinished)
                yield return null;

            const float fadeInDur = 0.65f;
            const float holdEnd = 2.15f;
            const float fadeOutDur = 0.65f;

            while (Elapsed < holdEnd && !_skipRequested)
            {
                Elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (Elapsed <= fadeInDur)
                {
                    float t = Mathf.Clamp01(Elapsed / fadeInDur);
                    float e = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic
                    if (logoCanvasGroup != null) logoCanvasGroup.alpha = e;
                    if (logoRect != null) logoRect.localScale = Vector3.one * Mathf.Lerp(0.93f, 1.00f, e);
                }
                else
                {
                    if (logoCanvasGroup != null) logoCanvasGroup.alpha = 1f;
                    float ht = Elapsed - fadeInDur;
                    if (logoRect != null) logoRect.localScale = Vector3.one * (1.00f + ht * 0.014f);
                }

                if (ambientGlowImg != null)
                {
                    float pulse = 0.24f + 0.14f * Mathf.Sin(Elapsed * 2.4f);
                    Color gc = ambientGlowImg.color;
                    gc.a = Elapsed < fadeInDur ? pulse * (Elapsed / fadeInDur) : pulse;
                    ambientGlowImg.color = gc;
                }

                if (skipHintText != null)
                {
                    float ha = Mathf.Clamp01((Elapsed - 0.55f) / 0.35f) * (0.66f + 0.22f * Mathf.Sin(Elapsed * 3.8f));
                    Color hc = skipHintText.color;
                    hc.a = Elapsed >= 0.55f ? ha : 0f;
                    skipHintText.color = hc;
                }
                yield return null;
            }

            float fo = 0f;
            float dur = _skipRequested ? 0.32f : fadeOutDur;
            float startLogoAlpha = logoCanvasGroup != null ? logoCanvasGroup.alpha : 1f;
            while (fo < dur)
            {
                fo += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(fo / dur);
                if (logoCanvasGroup != null) logoCanvasGroup.alpha = Mathf.Lerp(startLogoAlpha, 0f, t);
                if (rootCanvasGroup != null) rootCanvasGroup.alpha = 1f - t * t;
                yield return null;
            }

            _routine = null;
            FinishSplash();
        }

        private void FinishSplash()
        {
            IsPlaying = false;
            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 0f;
                rootCanvasGroup.blocksRaycasts = false;
                rootCanvasGroup.interactable = false;
            }
            if (overlayRoot != null) overlayRoot.SetActive(false);
            var cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }
    }
}
