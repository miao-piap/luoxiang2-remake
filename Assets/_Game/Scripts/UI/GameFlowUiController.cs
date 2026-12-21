using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// Manages bilingual Title Overlay, Pause Menu, Defeat Respawn Screen, and Chapter 1 Victory Screen.
    /// </summary>
    public sealed class GameFlowUiController : MonoBehaviour
    {
        public GameObject hudRoot;
        public TouchControlsView touchControls;
        public OpeningCutsceneView openingCutscene;

        [Header("Title Panel")]
        public GameObject titlePanel;
        public Text titleMainText;
        public Text titleSubText;
        public Button startNewButton;
        public Text startNewBtnText;
        public Button continueButton;
        public Text continueBtnText;
        public Button titleLangButton;
        public Text titleLangBtnText;
        public Button titleTouchButton;
        public Text titleTouchBtnText;
        public Button titleQuitButton;
        public Text titleQuitBtnText;

        [Header("Pause Panel")]
        public GameObject pausePanel;
        public Text pauseTitleText;
        public Button resumeButton;
        public Text resumeBtnText;
        public Button pauseRestartButton;
        public Text pauseRestartBtnText;
        public Button pauseLangButton;
        public Text pauseLangBtnText;
        public Button pauseTouchButton;
        public Text pauseTouchBtnText;
        public Button pauseQuitButton;
        public Text pauseQuitBtnText;

        [Header("Defeat Panel")]
        public GameObject defeatPanel;
        public Text defeatTitleText;
        public Button respawnBellButton;
        public Text respawnBellBtnText;
        public Button defeatRestartButton;
        public Text defeatRestartBtnText;

        [Header("Victory Panel")]
        public GameObject victoryPanel;
        public Text victoryTitleText;
        public Text victoryDescText;
        public Button victoryReplayButton;
        public Text victoryReplayBtnText;

        private void Start()
        {
            WireEvents();
            Loc.OnLanguageChanged += RefreshAllLabels;
            RefreshAllLabels();
            ShowTitleScreen();
        }

        private void OnDestroy()
        {
            Loc.OnLanguageChanged -= RefreshAllLabels;
        }

        private void WireEvents()
        {
            startNewButton?.onClick.AddListener(OnClickNewGame);
            continueButton?.onClick.AddListener(OnClickContinue);
            titleLangButton?.onClick.AddListener(OnClickToggleLanguage);
            titleTouchButton?.onClick.AddListener(OnClickToggleTouch);
            titleQuitButton?.onClick.AddListener(OnClickQuit);

            resumeButton?.onClick.AddListener(OnClickResume);
            pauseRestartButton?.onClick.AddListener(OnClickRestartGameplayDirect);
            pauseLangButton?.onClick.AddListener(OnClickToggleLanguage);
            pauseTouchButton?.onClick.AddListener(OnClickToggleTouch);
            pauseQuitButton?.onClick.AddListener(OnClickQuit);

            respawnBellButton?.onClick.AddListener(OnClickContinue);
            defeatRestartButton?.onClick.AddListener(OnClickRestartGameplayDirect);

            victoryReplayButton?.onClick.AddListener(OnClickRestartGameplayDirect);

            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnBothHeroesDown += ShowDefeatScreen;
            if (Chapter1StageDirector.Instance != null)
                Chapter1StageDirector.Instance.OnChapterVictory += ShowVictoryScreen;
        }

        private void Update()
        {
            var input = InputIntentSource.Instance;
            if (input != null && input.PausePressed)
            {
                if (openingCutscene != null && openingCutscene.IsPlaying) return;
                if (titlePanel != null && titlePanel.activeSelf) return;
                if (defeatPanel != null && defeatPanel.activeSelf) return;
                if (victoryPanel != null && victoryPanel.activeSelf) return;

                if (pausePanel != null && pausePanel.activeSelf)
                    OnClickResume();
                else
                    ShowPauseScreen();
            }
        }

        public void ShowTitleScreen()
        {
            SetActivePanel(titlePanel);
            if (hudRoot != null) hudRoot.SetActive(false);
            if (touchControls != null && touchControls.touchLayerRoot != null)
                touchControls.touchLayerRoot.SetActive(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            GameFeelDirector.Instance?.SetMenuPause(false);

            // Keep Title Screen camera strictly inside the dusk alley backdrop (zero exterior/interior seam!)
            var camRig = Chapter1StageDirector.Instance != null ? Chapter1StageDirector.Instance.cameraRig : null;
            if (camRig != null)
            {
                camRig.SetStageBounds(0f, StreetBounds.WorldLength);
                camRig.SnapToHero();
            }

            if (continueButton != null)
            {
                bool hasProgress = SaveService.Data.checkpointIndex > 0 || SaveService.Data.unlockedWeaponIds.Count > 0;
                continueButton.gameObject.SetActive(hasProgress);
            }
            RefreshAllLabels();
        }

        public void OnClickNewGame()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            SetActivePanel(null);
            if (openingCutscene != null)
            {
                if (hudRoot != null) hudRoot.SetActive(false);
                if (touchControls != null && touchControls.touchLayerRoot != null)
                    touchControls.touchLayerRoot.SetActive(false);
                if (InputIntentSource.Instance != null)
                    InputIntentSource.Instance.ControlsEnabled = false;
                GameFeelDirector.Instance?.SetMenuPause(false);
                openingCutscene.PlayOpening(StartGameplayAfterCutscene);
            }
            else
            {
                StartGameplayAfterCutscene();
            }
        }

        public void OnClickRestartGameplayDirect()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            SetActivePanel(null);
            StartGameplayAfterCutscene();
        }

        private void StartGameplayAfterCutscene()
        {
            if (hudRoot != null) hudRoot.SetActive(true);
            touchControls?.RefreshVisibility();
            Chapter1StageDirector.Instance?.BeginNewGame();
        }

        public void OnClickContinue()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            SetActivePanel(null);
            if (hudRoot != null) hudRoot.SetActive(true);
            touchControls?.RefreshVisibility();
            Chapter1StageDirector.Instance?.ContinueFromCheckpoint();
        }

        public void ShowPauseScreen()
        {
            AudioDirector.Instance?.Play(SfxId.UiCancel);
            SetActivePanel(pausePanel);
            GameFeelDirector.Instance?.SetMenuPause(true);
            RefreshAllLabels();
        }

        public void OnClickResume()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            SetActivePanel(null);
            GameFeelDirector.Instance?.SetMenuPause(false);
            touchControls?.RefreshVisibility();
        }

        private void ShowDefeatScreen()
        {
            SetActivePanel(defeatPanel);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            RefreshAllLabels();
        }

        private void ShowVictoryScreen()
        {
            SetActivePanel(victoryPanel);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            RefreshAllLabels();
            if (victoryDescText != null && HeroPartyDirector.Instance != null)
            {
                var p = HeroPartyDirector.Instance;
                string stats = Loc.IsZh
                    ? $"\n\n金闪招架：{p.TotalParries} 次   |   失衡连携：{p.TotalChains} 次   |   已解锁武器：{p.UnlockedWeapons.Count}/3"
                    : $"\n\nGold Parries: {p.TotalParries}   |   Chain Finishers: {p.TotalChains}   |   Weapons Unlocked: {p.UnlockedWeapons.Count}/3";
                victoryDescText.text = Loc.Get("victory_desc") + stats;
            }
        }

        private void OnClickToggleLanguage()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            Loc.ToggleLanguage();
        }

        private void OnClickToggleTouch()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            bool next = !SaveService.Data.showTouchOnDesktop;
            SaveService.SetShowTouchOnDesktop(next);
            if (titlePanel == null || !titlePanel.activeSelf)
                touchControls?.RefreshVisibility();
            RefreshAllLabels();
        }

        private void OnClickQuit()
        {
            Application.Quit();
        }

        private void SetActivePanel(GameObject target)
        {
            if (titlePanel != null) titlePanel.SetActive(target == titlePanel);
            if (pausePanel != null) pausePanel.SetActive(target == pausePanel);
            if (defeatPanel != null) defeatPanel.SetActive(target == defeatPanel);
            if (victoryPanel != null) victoryPanel.SetActive(target == victoryPanel);
        }

        public void RefreshAllLabels()
        {
            bool touchOn = Application.isMobilePlatform || SaveService.Data.showTouchOnDesktop;
            string touchLabel = Loc.Get(touchOn ? "btn_touch_on" : "btn_touch_off");

            SetText(titleMainText, Loc.Get("game_title"));
            string sub = Loc.Get("game_subtitle");
            if (titleSubText != null)
            {
                titleSubText.text = sub;
                titleSubText.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            }
            SetText(startNewBtnText, Loc.Get("btn_start"));
            SetText(continueBtnText, Loc.Get("btn_continue"));
            SetText(titleLangBtnText, Loc.Get("btn_lang"));
            SetText(titleTouchBtnText, touchLabel);
            SetText(titleQuitBtnText, Loc.Get("btn_quit"));

            SetText(pauseTitleText, Loc.Get("pause_title"));
            SetText(resumeBtnText, Loc.Get("btn_resume"));
            SetText(pauseRestartBtnText, Loc.Get("btn_restart"));
            SetText(pauseLangBtnText, Loc.Get("btn_lang"));
            SetText(pauseTouchBtnText, touchLabel);
            SetText(pauseQuitBtnText, Loc.Get("btn_quit"));

            SetText(defeatTitleText, Loc.Get("defeat_title"));
            SetText(respawnBellBtnText, Loc.Get("btn_respawn"));
            SetText(defeatRestartBtnText, Loc.Get("btn_restart"));

            SetText(victoryTitleText, Loc.Get("victory_title"));
            SetText(victoryDescText, Loc.Get("victory_desc"));
            SetText(victoryReplayBtnText, Loc.Get("btn_restart"));
        }

        private static void SetText(Text t, string val)
        {
            if (t != null) t.text = val;
        }
    }
}
