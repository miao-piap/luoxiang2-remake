using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// RPG Immersion, Cinematic Letterbox, Interactive Tutorial Objective Card & Freeze-Frame Parry Prompt!
    /// Keeps storytelling sharp and unobtrusive during gameplay.
    /// </summary>
    public sealed class DialogueBannerView : MonoBehaviour
    {
        public static DialogueBannerView Instance { get; private set; }

        [Header("Dialogue Banner")]
        public GameObject dialogueRoot;
        public GameObject speakerFrameRoot;
        public Image speakerPortraitImg;
        public RectTransform dialogueTextBlockRect;
        public Text speakerNameText;
        public Text dialogueBodyText;
        public Text dialogueSkipText;
        public Graphic dialogueContinueStar;
        public Button tutorialClickCatcherButton;
        public Button backlogButton;
        public Text backlogButtonText;
        public Sprite luoPortrait;
        public Sprite luoRagePortrait;
        public Sprite xiaPortrait;
        public Sprite zhuoPortrait;
        public Sprite wuShuruiPortrait;
        public Sprite tricksterPortrait;
        public Sprite guardPortrait;

        [Header("Cinematic Letterbox & Boss Title Card")]
        public RectTransform topLetterboxBar;
        public RectTransform bottomLetterboxBar;
        public GameObject bossCardRoot;
        public Text bossCardTitleText;
        public Text bossCardSubText;

        [Header("Interactive Tutorial Objective Card")]
        public GameObject tutorialCardRoot;
        public Text tutorialTitleText;
        public Text tutorialBodyText;

        [Header("Freeze-Frame Interactive Parry Prompt")]
        public GameObject parryPromptRoot;
        public Text parryPromptTitleText;
        public Text parryPromptBodyText;

        [Header("Screen Fade Transition")]
        public Image screenFadeOverlay;

        public bool IsBossCardVisible => bossCardRoot != null && bossCardRoot.activeSelf;
        public bool IsDialogueVisible => dialogueRoot != null && dialogueRoot.activeSelf;
        public bool IsMandatoryDialogueActive { get; private set; }

        // Hard cap on a mandatory (time-freezing) dialogue. Normal play
        // dismisses by tap/key long before this; the cap only fires if
        // the dismiss path is somehow unreachable, so timeScale and
        // controls can never stay frozen forever.
        public const float MandatoryDialogueTimeoutSec = 75f;

        private float _dialogueTimer;
        private float _mandatoryGraceTimer;
        private float _mandatoryElapsed;
        private float _parryFreezeTimeout;
        private bool _parryFreezeActive;
        private Coroutine _bossIntroRoutine;
        private Coroutine _fadeRoutine;
        private System.Action _pendingFadeMidpoint;
        private double _fadeDeadlineRealtime;

        private void Awake()
        {
            Instance = this;
            if (backlogButton != null)
            {
                backlogButton.onClick.RemoveAllListeners();
                backlogButton.onClick.AddListener(StoryBacklogView.Open);
            }
            if (tutorialClickCatcherButton != null)
            {
                tutorialClickCatcherButton.onClick.RemoveAllListeners();
                tutorialClickCatcherButton.onClick.AddListener(TryDismissMandatoryFromUser);
                tutorialClickCatcherButton.gameObject.SetActive(false);
            }
            HideAllInstant();
            GameplayUiEvents.OnShowDialogue += ShowDialogue;
            GameplayUiEvents.OnShowBossIntro += ShowBossIntroCinematic;
            GameplayUiEvents.OnSetTutorialCard += SetTutorialCard;
            GameplayUiEvents.OnTriggerParryFreeze += TriggerInteractiveParryFreeze;
            GameplayUiEvents.OnScreenFadeTransition += StartScreenFadeTransition;
            GameplayUiEvents.OnClearDialogue += HideDialogueInstant;
        }

        private void OnDisable()
        {
            // Being hidden mid-dialogue/mid-fade must not strand the
            // pause layer, the controls lock, a story waiter, or a
            // black raycast-blocking overlay.
            FlushFadeTransition();
            if (IsMandatoryDialogueActive || IsDialogueVisible)
                DismissDialogue();
        }

        private void OnDestroy()
        {
            FlushFadeTransition();
            ReleaseMandatoryLock();
            GameplayUiEvents.OnShowDialogue -= ShowDialogue;
            GameplayUiEvents.OnShowBossIntro -= ShowBossIntroCinematic;
            GameplayUiEvents.OnSetTutorialCard -= SetTutorialCard;
            GameplayUiEvents.OnTriggerParryFreeze -= TriggerInteractiveParryFreeze;
            GameplayUiEvents.OnScreenFadeTransition -= StartScreenFadeTransition;
            GameplayUiEvents.OnClearDialogue -= HideDialogueInstant;
        }

        private void HideDialogueInstant()
        {
            bool wasShowing = IsDialogueVisible || IsMandatoryDialogueActive;
            AudioDirector.Instance?.StopVoice();
            ReleaseMandatoryLock();
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
            if (tutorialClickCatcherButton != null) tutorialClickCatcherButton.gameObject.SetActive(false);
            _dialogueTimer = 0f;
            // A story routine may be waiting on this dialogue; clearing
            // it must release the waiter, not hang it.
            if (wasShowing)
                GameplayUiEvents.EmitDialogueDismissed();
        }

        public void StartScreenFadeTransition(float fadeOutSec, float fadeInSec, System.Action onMidpoint)
        {
            if (screenFadeOverlay == null)
            {
                onMidpoint?.Invoke();
                return;
            }
            // A new transition superseding an unfinished one completes
            // the old midpoint immediately instead of dropping it (the
            // zone switch it carries must never be lost).
            FlushFadeTransition();
            _pendingFadeMidpoint = onMidpoint;
            _fadeDeadlineRealtime = Time.realtimeSinceStartupAsDouble
                + Mathf.Max(0.05f, fadeOutSec) + Mathf.Max(0.05f, fadeInSec) + 2.0;
            _fadeRoutine = StartCoroutine(RunScreenFadeTransition(fadeOutSec, fadeInSec));
        }

        /// <summary>
        /// Force-finish any in-flight fade: run its midpoint exactly
        /// once and clear the overlay so it cannot block input.
        /// </summary>
        public void FlushFadeTransition()
        {
            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }
            var midpoint = _pendingFadeMidpoint;
            _pendingFadeMidpoint = null;
            ClearFadeOverlay();
            if (midpoint != null)
            {
                try { midpoint.Invoke(); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        private void ClearFadeOverlay()
        {
            if (screenFadeOverlay == null) return;
            screenFadeOverlay.color = new Color(0f, 0f, 0f, 0f);
            screenFadeOverlay.raycastTarget = false;
            screenFadeOverlay.gameObject.SetActive(false);
        }

        private void InvokePendingFadeMidpoint()
        {
            var midpoint = _pendingFadeMidpoint;
            _pendingFadeMidpoint = null;
            if (midpoint == null) return;
            try { midpoint.Invoke(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        private IEnumerator RunScreenFadeTransition(float fadeOutSec, float fadeInSec)
        {
            screenFadeOverlay.gameObject.SetActive(true);
            screenFadeOverlay.raycastTarget = true;
            float t = 0f;
            float fo = Mathf.Max(0.05f, fadeOutSec);
            while (t < fo)
            {
                t += Time.unscaledDeltaTime;
                screenFadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / fo));
                yield return null;
            }
            screenFadeOverlay.color = Color.black;
            // Midpoint exceptions are contained so fade-in always runs.
            InvokePendingFadeMidpoint();
            yield return null;
            t = 0f;
            float fi = Mathf.Max(0.05f, fadeInSec);
            while (t < fi)
            {
                t += Time.unscaledDeltaTime;
                screenFadeOverlay.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / fi));
                yield return null;
            }
            ClearFadeOverlay();
            _fadeRoutine = null;
        }

        public void HideAllInstant()
        {
            bool wasShowing = IsDialogueVisible || IsMandatoryDialogueActive;
            AudioDirector.Instance?.StopVoice();
            ReleaseMandatoryLock();
            if (wasShowing)
                GameplayUiEvents.EmitDialogueDismissed();
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
            if (bossCardRoot != null) bossCardRoot.SetActive(false);
            if (tutorialCardRoot != null) tutorialCardRoot.SetActive(false);
            if (parryPromptRoot != null) parryPromptRoot.SetActive(false);
            if (tutorialClickCatcherButton != null) tutorialClickCatcherButton.gameObject.SetActive(false);
            if (topLetterboxBar != null) topLetterboxBar.sizeDelta = new Vector2(0f, 0f);
            if (bottomLetterboxBar != null) bottomLetterboxBar.sizeDelta = new Vector2(0f, 0f);
            _parryFreezeActive = false;
            _dialogueTimer = 0f;
        }

        public void SetTutorialCard(bool visible, string title, string body)
        {
            if (tutorialCardRoot == null) return;
            bool show = visible && !IsBossCardVisible;
            tutorialCardRoot.SetActive(show);
            if (show)
            {
                if (tutorialTitleText != null) tutorialTitleText.text = title;
                if (tutorialBodyText != null) tutorialBodyText.text = body;
            }
        }

        public void ShowDialogue(HeroId? speakerHero, string speakerName, string body, float autoSeconds = 3.8f, bool isMandatory = false, string voiceKey = null)
        {
            if (dialogueRoot == null)
            {
                // Broken wiring must fail open: release any waiter and
                // never acquire the freeze for a dialogue nobody can see.
                Debug.LogError("[DialogueBannerView] dialogueRoot missing; dialogue skipped.");
                ReleaseMandatoryLock();
                GameplayUiEvents.EmitDialogueDismissed();
                return;
            }
            dialogueRoot.SetActive(true);
            StoryBacklogView.Record(speakerName, body, voiceKey);
            if (backlogButtonText != null) backlogButtonText.text = Loc.Get("backlog_btn");
            if (!string.IsNullOrEmpty(voiceKey))
                AudioDirector.Instance?.PlayVoice(voiceKey);
            else
                AudioDirector.Instance?.StopVoice();
            _dialogueTimer = autoSeconds;
            if (speakerNameText != null) speakerNameText.text = speakerName;
            if (dialogueBodyText != null) dialogueBodyText.text = body;
            if (dialogueSkipText != null)
                dialogueSkipText.text = Loc.Get(isMandatory ? "dlg_tut_confirm" : "dlg_skip");
            if (speakerPortraitImg != null)
            {
                Sprite sp = speakerHero == HeroId.Xia ? xiaPortrait
                    : (speakerHero == HeroId.Luo ? luoPortrait
                        : (speakerHero == HeroId.Zhuo ? zhuoPortrait : null));
                if (sp == null && !string.IsNullOrEmpty(speakerName))
                {
                    if (speakerName.Contains("卓佳滨") || speakerName.Contains("Zhuo"))
                        sp = zhuoPortrait;
                    else if (speakerName.Contains("吴书睿") || speakerName.Contains("Wu Shurui")
                        || speakerName.Contains("提夫林") || speakerName.Contains("Tiefling"))
                        sp = wuShuruiPortrait;
                    else if (speakerName.Contains("保安") || speakerName.Contains("Guard"))
                        sp = guardPortrait;
                    else if (speakerName.Contains("恶作剧") || speakerName.Contains("Trickster"))
                        sp = tricksterPortrait;
                }
                speakerPortraitImg.sprite = sp;
                speakerPortraitImg.enabled = sp != null;
                if (speakerFrameRoot != null) speakerFrameRoot.SetActive(sp != null);
                if (dialogueTextBlockRect != null)
                {
                    float leftOffset = sp != null ? 120f : 0f;
                    dialogueTextBlockRect.offsetMin = new Vector2(leftOffset, dialogueTextBlockRect.offsetMin.y);
                }
            }
            else if (speakerFrameRoot != null)
            {
                speakerFrameRoot.SetActive(false);
                if (dialogueTextBlockRect != null)
                    dialogueTextBlockRect.offsetMin = new Vector2(0f, dialogueTextBlockRect.offsetMin.y);
            }

            if (isMandatory)
            {
                IsMandatoryDialogueActive = true;
                _mandatoryGraceTimer = 0.25f;
                _mandatoryElapsed = 0f;
                if (tutorialClickCatcherButton != null) tutorialClickCatcherButton.gameObject.SetActive(true);
                HeroPartyDirector.Instance?.FreezeHeroForTutorial();
                GameFeelDirector.Instance?.AcquirePause(PauseOwner.TutorialDialogue);
                if (InputIntentSource.Instance != null) InputIntentSource.Instance.ControlsEnabled = false;
            }
            else if (IsMandatoryDialogueActive)
            {
                // A plain line replacing a mandatory one ends the
                // mandatory wait; notify whoever was blocked on it.
                ReleaseMandatoryLock();
                GameplayUiEvents.EmitDialogueDismissed();
            }
        }

        private void TryDismissMandatoryFromUser()
        {
            if (!IsMandatoryDialogueActive || _mandatoryGraceTimer > 0f) return;
            AudioDirector.Instance?.Play(SfxId.DialogueNext, 0.03f);
            DismissDialogue();
        }

        private void ReleaseMandatoryLock()
        {
            if (!IsMandatoryDialogueActive) return;
            IsMandatoryDialogueActive = false;
            _mandatoryGraceTimer = 0f;
            _mandatoryElapsed = 0f;
            if (tutorialClickCatcherButton != null) tutorialClickCatcherButton.gameObject.SetActive(false);
            var feel = GameFeelDirector.Instance;
            feel?.ReleasePause(PauseOwner.TutorialDialogue);
            var cut = UnityEngine.Object.FindAnyObjectByType<OpeningCutsceneView>(FindObjectsInactive.Include);
            bool cutscenePlaying = cut != null && cut.IsPlaying;
            bool storyLocked = Chapter1StageDirector.Instance != null && Chapter1StageDirector.Instance.IsStorySequenceActive;
            if (InputIntentSource.Instance != null && (feel == null || !feel.IsPaused) && !cutscenePlaying && !storyLocked)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        public void DismissDialogue()
        {
            AudioDirector.Instance?.StopVoice();
            _dialogueTimer = 0f;
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
            ReleaseMandatoryLock();
            GameplayUiEvents.EmitDialogueDismissed();
        }

        public void ShowBossIntroCinematic(string bossTitle, string subtitle, string tauntLine)
        {
            if (_bossIntroRoutine != null) StopCoroutine(_bossIntroRoutine);
            _bossIntroRoutine = StartCoroutine(BossIntroRoutine(bossTitle, subtitle, tauntLine));
        }

        private IEnumerator BossIntroRoutine(string bossTitle, string subtitle, string tauntLine)
        {
            // Presentation Mutex: clear dialogue & callouts before Boss Title Card so nothing stacks!
            ClearInteractiveParryFreeze();
            DismissDialogue();
            var hud = UnityEngine.Object.FindAnyObjectByType<HudView>();
            if (hud != null && hud.calloutText != null) hud.calloutText.gameObject.SetActive(false);

            if (bossCardRoot != null) bossCardRoot.SetActive(true);
            if (bossCardTitleText != null) bossCardTitleText.text = bossTitle;
            if (bossCardSubText != null) bossCardSubText.text = subtitle;

            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float h = Mathf.Lerp(0f, 80f, t / 0.22f);
                if (topLetterboxBar != null) topLetterboxBar.sizeDelta = new Vector2(0f, h);
                if (bottomLetterboxBar != null) bottomLetterboxBar.sizeDelta = new Vector2(0f, h);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(1.35f);

            if (bossCardRoot != null) bossCardRoot.SetActive(false);
            t = 0f;
            while (t < 0.24f)
            {
                t += Time.unscaledDeltaTime;
                float h = Mathf.Lerp(80f, 0f, t / 0.24f);
                if (topLetterboxBar != null) topLetterboxBar.sizeDelta = new Vector2(0f, h);
                if (bottomLetterboxBar != null) bottomLetterboxBar.sizeDelta = new Vector2(0f, h);
                yield return null;
            }
            if (topLetterboxBar != null) topLetterboxBar.sizeDelta = new Vector2(0f, 0f);
            if (bottomLetterboxBar != null) bottomLetterboxBar.sizeDelta = new Vector2(0f, 0f);

            // THEN show Boss taunt line cleanly after Title Card clears!
            ShowDialogue(null, bossTitle, tauntLine, 2.8f);
            _bossIntroRoutine = null;
        }

        public void TriggerInteractiveParryFreeze()
        {
            if (_parryFreezeActive || IsBossCardVisible) return;
            _parryFreezeActive = true;
            _parryFreezeTimeout = 3.5f;
            if (parryPromptRoot != null) parryPromptRoot.SetActive(true);
            if (parryPromptTitleText != null) parryPromptTitleText.text = Loc.Get("dlg_parry_freeze_title");
            if (parryPromptBodyText != null) parryPromptBodyText.text = Loc.Get("dlg_parry_freeze_body");
            GameFeelDirector.Instance?.TriggerGuidedTutorialSlowMo(3.5f);
        }

        public void ClearInteractiveParryFreeze()
        {
            if (!_parryFreezeActive) return;
            _parryFreezeActive = false;
            if (parryPromptRoot != null) parryPromptRoot.SetActive(false);
            GameFeelDirector.Instance?.ClearGuidedTutorialSlowMo();
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;
            var input = InputIntentSource.Instance;

            // Fade watchdog: a transition that overruns its budget is
            // force-finished (midpoint + overlay clear) instead of
            // leaving the screen black and input blocked.
            if (_fadeRoutine != null && Time.realtimeSinceStartupAsDouble > _fadeDeadlineRealtime)
            {
                Debug.LogError("[DialogueBannerView] Screen fade overran; force-finishing transition.");
                FlushFadeTransition();
            }

            // Mandatory dialogue whose root was hidden externally can
            // never be dismissed by the player; recover immediately.
            if (IsMandatoryDialogueActive && !IsDialogueVisible)
                DismissDialogue();
            if (IsBossCardVisible && _parryFreezeActive)
                ClearInteractiveParryFreeze();

            if (dialogueRoot != null && dialogueRoot.activeSelf)
            {
                if (dialogueContinueStar != null)
                {
                    Color sc = dialogueContinueStar.color;
                    sc.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5.2f);
                    dialogueContinueStar.color = sc;
                }
                if (!StoryBacklogView.IsOpen)
                {
                    if (IsMandatoryDialogueActive)
                    {
                        // Mandatory tutorial: freeze until player explicitly presses Space/Enter/J or clicks!
                        // The elapsed cap is only an anti-softlock net for an
                        // unreachable dismiss path.
                        _mandatoryElapsed += udt;
                        if (_mandatoryElapsed >= MandatoryDialogueTimeoutSec)
                        {
                            Debug.LogError("[DialogueBannerView] Mandatory dialogue timed out; auto-dismissing to restore time/controls.");
                            DismissDialogue();
                        }
                        else if (_mandatoryGraceTimer > 0f)
                            _mandatoryGraceTimer -= udt;
                        else if (input != null && input.RawCutsceneAdvancePressed)
                            DismissDialogue();
                    }
                    else
                    {
                        _dialogueTimer -= udt;
                        if (_dialogueTimer <= 0f || (input != null && input.RawCutsceneAdvancePressed && _dialogueTimer < 3.4f))
                            DismissDialogue();
                    }
                }
            }

            if (_parryFreezeActive)
            {
                _parryFreezeTimeout -= udt;
                if (_parryFreezeTimeout <= 0f || (input != null && (input.SwapPressed || input.DashPressed)))
                    ClearInteractiveParryFreeze();
            }
        }
    }
}
