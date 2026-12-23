using System;
using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    public enum CutsceneSpeaker
    {
        Narrator = 0,
        Luo = 1,
        Xia = 2,
        Trickster = 3,
        Guard = 4,
        Tiefling = 5,
        WuShurui = 6
    }

    public enum CutsceneFx
    {
        None = 0,
        FlashSoft = 1,
        GlitchBurst = 2,
        ShakeFlash = 3,
        GateCreak = 4
    }

    /// <summary>
    /// Full-bleed Streets of Rage 4 style comic-panel CG cutscene player:
    /// Ken Burns zoom/pan, CRT glitch flicker, screen shake, speaker portraits,
    /// bilingual EN/ZH typewriter subtitles, click/Space advance, and Skip button.
    /// </summary>
    public sealed class OpeningCutsceneView : MonoBehaviour
    {
        private struct CutsceneBeat
        {
            public int PanelIndex;
            public string ActKey;
            public CutsceneSpeaker Speaker;
            public string LineKey;
            public CutsceneFx Fx;
            public float ZoomStart;
            public float ZoomEnd;
            public Vector2 PanStart;
            public Vector2 PanEnd;
        }

        private static readonly CutsceneBeat[] OpeningBeats =
        {
            // Act 0: Previously (5 beats across CG 0..2)
            new CutsceneBeat { PanelIndex = 0, ActKey = "cut_act_recap",   Speaker = CutsceneSpeaker.Narrator,  LineKey = "cut_line_0", Fx = CutsceneFx.FlashSoft,   ZoomStart = 1.00f, ZoomEnd = 1.055f, PanStart = new Vector2(-18f, 0f),  PanEnd = new Vector2(18f, 0f) },
            new CutsceneBeat { PanelIndex = 0, ActKey = "cut_act_recap",   Speaker = CutsceneSpeaker.Narrator,  LineKey = "cut_line_1", Fx = CutsceneFx.None,        ZoomStart = 1.05f, ZoomEnd = 1.08f,  PanStart = new Vector2(18f, 4f),   PanEnd = new Vector2(-12f, -4f) },
            new CutsceneBeat { PanelIndex = 1, ActKey = "cut_act_recap",   Speaker = CutsceneSpeaker.Narrator,  LineKey = "cut_line_2", Fx = CutsceneFx.FlashSoft,   ZoomStart = 1.00f, ZoomEnd = 1.05f,  PanStart = new Vector2(0f, -10f),  PanEnd = new Vector2(0f, 12f) },
            new CutsceneBeat { PanelIndex = 1, ActKey = "cut_act_recap",   Speaker = CutsceneSpeaker.Narrator,  LineKey = "cut_line_3", Fx = CutsceneFx.GlitchBurst, ZoomStart = 1.05f, ZoomEnd = 1.09f,  PanStart = new Vector2(0f, 10f),   PanEnd = new Vector2(0f, 22f) },
            new CutsceneBeat { PanelIndex = 2, ActKey = "cut_act_recap",   Speaker = CutsceneSpeaker.Narrator,  LineKey = "cut_line_4", Fx = CutsceneFx.FlashSoft,   ZoomStart = 1.00f, ZoomEnd = 1.055f, PanStart = new Vector2(-14f, 0f),  PanEnd = new Vector2(16f, 0f) },

            // Act 1: Home & Sudden Return (4 beats across CG 3..4)
            new CutsceneBeat { PanelIndex = 3, ActKey = "cut_act_opening", Speaker = CutsceneSpeaker.Luo,       LineKey = "cut_line_5", Fx = CutsceneFx.FlashSoft,   ZoomStart = 1.00f, ZoomEnd = 1.05f,  PanStart = new Vector2(-12f, 0f),  PanEnd = new Vector2(10f, 6f) },
            new CutsceneBeat { PanelIndex = 4, ActKey = "cut_act_opening", Speaker = CutsceneSpeaker.Luo,       LineKey = "cut_line_6", Fx = CutsceneFx.ShakeFlash,  ZoomStart = 1.03f, ZoomEnd = 1.08f,  PanStart = new Vector2(0f, 0f),    PanEnd = new Vector2(-12f, 6f) },
            new CutsceneBeat { PanelIndex = 4, ActKey = "cut_act_opening", Speaker = CutsceneSpeaker.Trickster, LineKey = "cut_line_7", Fx = CutsceneFx.GlitchBurst, ZoomStart = 1.05f, ZoomEnd = 1.10f,  PanStart = new Vector2(0f, 8f),    PanEnd = new Vector2(0f, 18f) },
            new CutsceneBeat { PanelIndex = 4, ActKey = "cut_act_opening", Speaker = CutsceneSpeaker.Xia,       LineKey = "cut_line_8", Fx = CutsceneFx.ShakeFlash,  ZoomStart = 1.06f, ZoomEnd = 1.03f,  PanStart = new Vector2(14f, -4f),  PanEnd = new Vector2(-8f, 0f) },

            // Act 2: Arrival Outside Hegang Village Gate (1 beat on CG 5)
            new CutsceneBeat { PanelIndex = 5, ActKey = "cut_act_ch1",     Speaker = CutsceneSpeaker.Luo,       LineKey = "cut_line_9", Fx = CutsceneFx.GateCreak,   ZoomStart = 1.00f, ZoomEnd = 1.05f,  PanStart = new Vector2(0f, -6f),   PanEnd = new Vector2(10f, 6f) }
        };

        private static readonly CutsceneBeat[] PostGateWuBeats =
        {
            new CutsceneBeat { PanelIndex = 6, ActKey = "cut_act_ch1_wu", Speaker = CutsceneSpeaker.Tiefling, LineKey = "dlg_wu_intro_1", Fx = CutsceneFx.FlashSoft,  ZoomStart = 1.00f, ZoomEnd = 1.06f,  PanStart = new Vector2(-16f, 0f),  PanEnd = new Vector2(18f, 4f) },
            new CutsceneBeat { PanelIndex = 6, ActKey = "cut_act_ch1_wu", Speaker = CutsceneSpeaker.Xia,      LineKey = "dlg_wu_intro_2", Fx = CutsceneFx.ShakeFlash, ZoomStart = 1.05f, ZoomEnd = 1.09f,  PanStart = new Vector2(16f, 4f),   PanEnd = new Vector2(-18f, 0f) },
            new CutsceneBeat { PanelIndex = 7, ActKey = "cut_act_ch1_wu", Speaker = CutsceneSpeaker.WuShurui, LineKey = "dlg_wu_intro_3", Fx = CutsceneFx.FlashSoft,  ZoomStart = 1.00f, ZoomEnd = 1.055f, PanStart = new Vector2(14f, -4f),  PanEnd = new Vector2(-12f, 6f) },
            new CutsceneBeat { PanelIndex = 7, ActKey = "cut_act_ch1_wu", Speaker = CutsceneSpeaker.Luo,      LineKey = "dlg_wu_intro_4", Fx = CutsceneFx.ShakeFlash, ZoomStart = 1.05f, ZoomEnd = 1.10f,  PanStart = new Vector2(-12f, 6f),  PanEnd = new Vector2(14f, -2f) },
            new CutsceneBeat { PanelIndex = 8, ActKey = "cut_act_ch1_wu", Speaker = CutsceneSpeaker.WuShurui, LineKey = "dlg_wu_intro_5", Fx = CutsceneFx.FlashSoft,  ZoomStart = 1.00f, ZoomEnd = 1.065f, PanStart = new Vector2(-10f, 0f),  PanEnd = new Vector2(22f, 6f) }
        };

        [Header("Root & Panels")]
        public GameObject overlayRoot;
        public GameObject hudRootToHide;
        public Sprite[] cgPanels;
        public Sprite luoPortrait;
        public Sprite xiaPortrait;
        public Sprite tricksterPortrait;
        public Sprite guardPortrait;
        public Sprite wuShuruiPortrait;

        [Header("Stage Visuals")]
        public RectTransform panelShakeRoot;
        public Image cgImage;
        public AspectRatioFitter cgAspectFitter;
        public Image flashOverlay;
        public Image glitchStripA;
        public Image glitchStripB;

        [Header("HUD & Controls")]
        public Text actBadgeText;
        public Text panelProgressText;
        public Button advanceButton;
        public Button skipButton;
        public Text skipButtonText;

        [Header("Dialogue Box")]
        public GameObject dialoguePanel;
        public GameObject speakerFrameRoot;
        public Image speakerPortraitImg;
        public Text speakerNameText;
        public Text bodyText;
        public Text continuePromptText;
        public Graphic continueStarGraphic;

        public bool IsPlaying { get; private set; }
        public int CurrentBeatIndex { get; private set; }
        public int TotalBeats => _activeBeats != null ? _activeBeats.Length : 0;

        private CutsceneBeat[] _activeBeats = OpeningBeats;
        private bool _restoreHudOnComplete;
        private bool _pausedTimeForCutscene;
        private Action _onComplete;
        private string _fullLine = "";
        private float _typeElapsed;
        private float _beatElapsed;
        private float _flashAlpha;
        private float _shakeRemaining;
        private float _shakeAmp;
        private float _glitchTimer;
        private bool _isFullyTyped;
        private const float CharsPerSecond = 45f;

        private void Awake()
        {
            if (advanceButton != null) advanceButton.onClick.AddListener(AdvanceOrFinishTyping);
            if (skipButton != null) skipButton.onClick.AddListener(SkipCutscene);
            Loc.OnLanguageChanged += HandleLanguageChanged;
            GameplayUiEvents.OnPlayStoryCutscene += HandlePlayStoryCutscene;
            if (!IsPlaying && overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void OnDisable() => FlushIfPlaying();

        private void OnDestroy()
        {
            FlushIfPlaying();
            Loc.OnLanguageChanged -= HandleLanguageChanged;
            GameplayUiEvents.OnPlayStoryCutscene -= HandlePlayStoryCutscene;
        }

        /// <summary>
        /// If the cutscene object is hidden/destroyed mid-sequence,
        /// complete it exactly once: release the pause layer and run
        /// the completion callback so the story flow cannot hang with
        /// controls disabled.
        /// </summary>
        private void FlushIfPlaying()
        {
            if (!IsPlaying) return;
            try { CompleteCutscene(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private void HandlePlayStoryCutscene(string sceneId, Action onComplete)
        {
            if (sceneId == "post_gate_wu")
                PlaySequence(PostGateWuBeats, onComplete, hideHudDuringPlay: true);
            else
                onComplete?.Invoke();
        }

        private void HandleLanguageChanged()
        {
            if (IsPlaying)
                ApplyBeat(CurrentBeatIndex, triggerFx: false, instantReveal: _isFullyTyped);
        }

        public void PlayOpening(Action onComplete)
        {
            PlaySequence(OpeningBeats, onComplete, hideHudDuringPlay: false);
        }

        private void PlaySequence(CutsceneBeat[] beats, Action onComplete, bool hideHudDuringPlay)
        {
            // Never overwrite a live sequence: its completion callback
            // and pause layer must be settled first.
            if (IsPlaying) CompleteCutscene();
            _activeBeats = beats != null && beats.Length > 0 ? beats : OpeningBeats;
            _onComplete = onComplete;
            IsPlaying = true;
            CurrentBeatIndex = 0;

            _restoreHudOnComplete = hideHudDuringPlay && hudRootToHide != null && hudRootToHide.activeSelf;
            if (hideHudDuringPlay)
            {
                // Clear any leftover world dialogue / callout banners from before the cutscene!
                DialogueBannerView.Instance?.DismissDialogue();
                var hud = hudRootToHide != null ? hudRootToHide.GetComponent<HudView>() : null;
                if (hud != null)
                {
                    if (hud.calloutRoot != null) hud.calloutRoot.SetActive(false);
                    if (hud.calloutText != null) hud.calloutText.gameObject.SetActive(false);
                }
            }
            if (_restoreHudOnComplete && hudRootToHide != null)
                hudRootToHide.SetActive(false);

            _pausedTimeForCutscene = hideHudDuringPlay;
            if (_pausedTimeForCutscene)
                GameFeelDirector.Instance?.AcquirePause(PauseOwner.Cutscene);

            AudioDirector.Instance?.TransitionMusic(_activeBeats == PostGateWuBeats ? MusicState.Boss : MusicState.TitleStory, 0.7f);

            if (overlayRoot != null)
            {
                overlayRoot.SetActive(true);
                overlayRoot.transform.SetAsLastSibling();
                var fade = overlayRoot.transform.parent != null ? overlayRoot.transform.parent.Find("ScreenFadeOverlay") : null;
                if (fade != null) fade.SetAsLastSibling();
            }
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            ApplyBeat(0, triggerFx: true, instantReveal: false);
        }

        public void AdvanceOrFinishTyping()
        {
            if (!IsPlaying) return;
            if (continueStarGraphic != null)
            {
                Color sc = continueStarGraphic.color;
                sc.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5.2f);
                continueStarGraphic.color = sc;
            }

            if (!_isFullyTyped)
            {
                _isFullyTyped = true;
                if (bodyText != null) bodyText.text = _fullLine;
                AudioDirector.Instance?.Play(SfxId.DialogueNext, 0.02f);
                return;
            }
            if (CurrentBeatIndex + 1 < _activeBeats.Length)
            {
                CurrentBeatIndex++;
                AudioDirector.Instance?.Play(SfxId.DialogueNext, 0.05f);
                ApplyBeat(CurrentBeatIndex, triggerFx: true, instantReveal: false);
            }
            else
            {
                CompleteCutscene();
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
        public void JumpToBeatForTest(int beatIndex)
        {
            if (!IsPlaying) return;
            CurrentBeatIndex = Mathf.Clamp(beatIndex, 0, _activeBeats.Length - 1);
            ApplyBeat(CurrentBeatIndex, triggerFx: true, instantReveal: true);
        }
#endif

        public void SkipCutscene()
        {
            if (!IsPlaying) return;
            AudioDirector.Instance?.Play(SfxId.UiCancel, 0.04f);
            CompleteCutscene();
        }

        private void CompleteCutscene()
        {
            if (!IsPlaying) return;
            AudioDirector.Instance?.StopVoice();
            IsPlaying = false;
            if (overlayRoot != null) overlayRoot.SetActive(false);
            if (panelShakeRoot != null)
            {
                panelShakeRoot.anchoredPosition = Vector2.zero;
                panelShakeRoot.localScale = Vector3.one;
            }
            HideGlitchStrips();
            if (_pausedTimeForCutscene)
            {
                _pausedTimeForCutscene = false;
                GameFeelDirector.Instance?.ReleasePause(PauseOwner.Cutscene);
            }
            if (_restoreHudOnComplete && hudRootToHide != null)
            {
                _restoreHudOnComplete = false;
                hudRootToHide.SetActive(true);
            }
            var cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }

        private void ApplyBeat(int idx, bool triggerFx, bool instantReveal)
        {
            var b = _activeBeats[Mathf.Clamp(idx, 0, _activeBeats.Length - 1)];
            _beatElapsed = 0f;
            _typeElapsed = 0f;
            _isFullyTyped = instantReveal;

            if (cgImage != null && cgPanels != null && b.PanelIndex >= 0 && b.PanelIndex < cgPanels.Length)
            {
                Sprite sp = cgPanels[b.PanelIndex];
                cgImage.sprite = sp;
                cgImage.preserveAspect = false;
                if (cgAspectFitter != null && sp != null && sp.rect.height > 0f)
                    cgAspectFitter.aspectRatio = sp.rect.width / sp.rect.height;
            }

            if (actBadgeText != null) actBadgeText.text = Loc.Get(b.ActKey);
            if (panelProgressText != null) panelProgressText.gameObject.SetActive(false);
            if (skipButtonText != null) skipButtonText.text = Loc.Get("cut_skip");
            if (continuePromptText != null) continuePromptText.text = Loc.Get("cut_next");

            _fullLine = Loc.Get(b.LineKey);
            if (bodyText != null) bodyText.text = instantReveal ? _fullLine : "";

            ResolveSpeaker(b.Speaker, out string spkName, out Sprite spkSpr, out Color spkColor);
            if (speakerNameText != null)
            {
                speakerNameText.text = spkName;
                speakerNameText.color = spkColor;
            }
            if (speakerFrameRoot != null) speakerFrameRoot.SetActive(spkSpr != null);
            if (speakerPortraitImg != null)
            {
                speakerPortraitImg.sprite = spkSpr;
                speakerPortraitImg.enabled = spkSpr != null;
            }
            float textLeft = spkSpr != null ? 140f : 0f;
            float bodyWidth = spkSpr != null ? 1040f : 1180f;
            if (speakerNameText != null)
                speakerNameText.rectTransform.anchoredPosition = new Vector2(textLeft, 0f);
            if (bodyText != null)
            {
                bodyText.rectTransform.anchoredPosition = new Vector2(textLeft, -48f);
                bodyText.rectTransform.sizeDelta = new Vector2(bodyWidth, 84f);
            }

            if (triggerFx)
            {
                // Japanese voice line for this beat; advancing/skipping stops it.
                StoryBacklogView.Record(spkName, _fullLine, b.LineKey);
                AudioDirector.Instance?.PlayVoice(b.LineKey);
                switch (b.Fx)
                {
                    case CutsceneFx.FlashSoft:
                        _flashAlpha = 0.42f;
                        break;
                    case CutsceneFx.GlitchBurst:
                        _flashAlpha = 0.36f;
                        _glitchTimer = 0.55f;
                        _shakeRemaining = 0.35f;
                        _shakeAmp = 14f;
                        AudioDirector.Instance?.Play(SfxId.HitShield, 0.25f);
                        break;
                    case CutsceneFx.ShakeFlash:
                        _flashAlpha = 0.72f;
                        _glitchTimer = 0.42f;
                        _shakeRemaining = 0.48f;
                        _shakeAmp = 22f;
                        AudioDirector.Instance?.Play(SfxId.ShieldBreak, 0.12f);
                        break;
                    case CutsceneFx.GateCreak:
                        _flashAlpha = 0.55f;
                        AudioDirector.Instance?.Play(SfxId.DoorLocked, 0.05f);
                        break;
                }
            }
        }

        private void ResolveSpeaker(CutsceneSpeaker speaker, out string label, out Sprite portrait, out Color color)
        {
            switch (speaker)
            {
                case CutsceneSpeaker.Luo:
                    label = Loc.HeroName(HeroId.Luo);
                    portrait = luoPortrait;
                    color = new Color(0.55f, 0.96f, 0.52f);
                    break;
                case CutsceneSpeaker.Xia:
                    label = Loc.HeroName(HeroId.Xia);
                    portrait = xiaPortrait;
                    color = new Color(0.45f, 0.90f, 1f);
                    break;
                case CutsceneSpeaker.Trickster:
                    label = Loc.Get("spk_trickster");
                    portrait = tricksterPortrait;
                    color = new Color(1f, 0.42f, 0.92f);
                    break;
                case CutsceneSpeaker.Guard:
                    label = Loc.Get("spk_guard");
                    portrait = guardPortrait;
                    color = new Color(1f, 0.84f, 0.30f);
                    break;
                case CutsceneSpeaker.Tiefling:
                    label = Loc.Get("spk_tiefling");
                    portrait = wuShuruiPortrait;
                    color = new Color(0.96f, 0.56f, 0.72f);
                    break;
                case CutsceneSpeaker.WuShurui:
                    label = Loc.Get("spk_wushurui");
                    portrait = wuShuruiPortrait;
                    color = new Color(0.96f, 0.56f, 0.72f);
                    break;
                default:
                    label = Loc.Get("spk_narrator");
                    portrait = null;
                    color = new Color(1f, 0.86f, 0.34f);
                    break;
            }
        }

        private void HideGlitchStrips()
        {
            if (glitchStripA != null) glitchStripA.enabled = false;
            if (glitchStripB != null) glitchStripB.enabled = false;
        }

        // Anti-softlock net: a beat left untouched this long advances
        // on its own, so a broken advance button / missing keyboard
        // can never freeze the game inside a cutscene forever.
        private const float BeatIdleTimeoutSec = 60f;

        private void Update()
        {
            if (!IsPlaying) return;
            float udt = Time.unscaledDeltaTime;
            _beatElapsed += udt;

            if (_beatElapsed >= BeatIdleTimeoutSec)
            {
                bool wasTyping = !_isFullyTyped;
                AdvanceOrFinishTyping();
                if (wasTyping && IsPlaying) _beatElapsed = 0f;
                return;
            }

            var input = InputIntentSource.Instance;
            if (input != null)
            {
                if (input.RawCutsceneSkipPressed)
                {
                    SkipCutscene();
                    return;
                }
                if (input.RawCutsceneAdvancePressed && _beatElapsed > 0.14f)
                {
                    AdvanceOrFinishTyping();
                    return;
                }
            }

            if (continueStarGraphic != null)
            {
                Color sc = continueStarGraphic.color;
                sc.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5.2f);
                continueStarGraphic.color = sc;
            }

            if (!_isFullyTyped)
            {
                _typeElapsed += udt;
                int shown = Mathf.FloorToInt(_typeElapsed * CharsPerSecond);
                if (shown >= _fullLine.Length)
                {
                    _isFullyTyped = true;
                    if (bodyText != null) bodyText.text = _fullLine;
                }
                else if (bodyText != null)
                {
                    bodyText.text = _fullLine.Substring(0, Mathf.Max(0, shown));
                }
            }

            // Ken Burns smooth zoom/pan + screen shake
            var b = _activeBeats[Mathf.Clamp(CurrentBeatIndex, 0, _activeBeats.Length - 1)];
            float kbU = Mathf.Clamp01(_beatElapsed / 6.5f);
            float scale = Mathf.Lerp(b.ZoomStart, b.ZoomEnd, kbU);
            Vector2 pan = Vector2.Lerp(b.PanStart, b.PanEnd, kbU);

            Vector2 shakeOff = Vector2.zero;
            if (_shakeRemaining > 0f)
            {
                _shakeRemaining -= udt;
                float damp = Mathf.Clamp01(_shakeRemaining / 0.45f);
                shakeOff = new Vector2(
                    UnityEngine.Random.Range(-_shakeAmp, _shakeAmp) * damp,
                    UnityEngine.Random.Range(-_shakeAmp, _shakeAmp) * damp);
            }

            if (panelShakeRoot != null)
            {
                panelShakeRoot.localScale = new Vector3(scale, scale, 1f);
                panelShakeRoot.anchoredPosition = pan + shakeOff;
            }

            // Flash decay
            if (flashOverlay != null)
            {
                if (_flashAlpha > 0f)
                {
                    _flashAlpha = Mathf.Max(0f, _flashAlpha - udt * 1.9f);
                    flashOverlay.enabled = true;
                    flashOverlay.color = new Color(1f, 0.96f, 1f, _flashAlpha);
                }
                else
                {
                    flashOverlay.enabled = false;
                }
            }

            // CRT glitch-popup strip flicker on Trickster God beats
            bool continuousTricksterGlitch = b.Speaker == CutsceneSpeaker.Trickster || b.Fx == CutsceneFx.GlitchBurst;
            if (_glitchTimer > 0f) _glitchTimer -= udt;
            if ((_glitchTimer > 0f || continuousTricksterGlitch) && UnityEngine.Random.value < (_glitchTimer > 0f ? 0.65f : 0.14f))
            {
                if (glitchStripA != null)
                {
                    glitchStripA.enabled = true;
                    glitchStripA.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(-80f, 80f), UnityEngine.Random.Range(-220f, 260f));
                    glitchStripA.rectTransform.sizeDelta = new Vector2(UnityEngine.Random.Range(420f, 1280f), UnityEngine.Random.Range(10f, 34f));
                    glitchStripA.color = new Color(0.18f, 0.96f, 1f, UnityEngine.Random.Range(0.18f, 0.42f));
                }
                if (glitchStripB != null)
                {
                    glitchStripB.enabled = true;
                    glitchStripB.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(-100f, 100f), UnityEngine.Random.Range(-180f, 240f));
                    glitchStripB.rectTransform.sizeDelta = new Vector2(UnityEngine.Random.Range(320f, 1080f), UnityEngine.Random.Range(8f, 26f));
                    glitchStripB.color = new Color(1f, 0.22f, 0.80f, UnityEngine.Random.Range(0.16f, 0.38f));
                }
            }
            else
            {
                HideGlitchStrips();
            }
        }
    }
}
