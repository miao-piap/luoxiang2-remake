using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// V21 Game Flow UI Controller (Default Chinese):
    /// - Title & Pause menus feature clean Settings (设置) & 3-Slot Save/Load (存档) buttons!
    /// - Replaces legacy inline EN/中文 and 触屏按键 buttons on Title & Pause.
    /// </summary>
    public sealed class GameFlowUiController : MonoBehaviour
    {
        public static GameFlowUiController Instance { get; private set; }

        public GameObject hudRoot;
        public TouchControlsView touchControls;
        public OpeningCutsceneView openingCutscene;
        public PiaomiaoSplashView piaomiaoSplash;

        [Header("Title Panel")]
        public GameObject titlePanel;
        public Text titleMainText;
        public Text titleSubText;
        public Button startNewButton;
        public Text startNewBtnText;
        public Button continueButton;
        public Text continueBtnText;
        public Button titleSettingsButton;
        public Text titleSettingsBtnText;
        public Button titleNoticeButton;
        public Text titleNoticeBtnText;
        public Image titleNoticeUnreadDot;
        public Text titleVersionText;
        public Button titleSaveButton;
        public Text titleSaveBtnText;
        public Button titleQuitButton;
        public Text titleQuitBtnText;
        // Legacy unused slots kept null-safe
        public Button titleLangButton;
        public Text titleLangBtnText;
        public Button titleTouchButton;
        public Text titleTouchBtnText;

        [Header("Pause Panel")]
        public GameObject pausePanel;
        public Image pauseHeroPortraitImg;
        public Text pauseHeroNameText;
        public Text pauseLocationText;
        public Sprite luoPortrait;
        public Sprite luoRagePortrait;
        public Sprite xiaPortrait;
        public Text pauseTitleText;
        public Button resumeButton;
        public Text resumeBtnText;
        public Button pauseRestartButton;
        public Text pauseRestartBtnText;
        public Button pauseNoticeButton;
        public Text pauseNoticeBtnText;
        public Button pauseSettingsButton;
        public Text pauseSettingsBtnText;
        public Button pauseSaveButton;
        public Text pauseSaveBtnText;
        public Button pauseBacklogButton;
        public Text pauseBacklogBtnText;
        public Button pauseQuitButton;
        public Text pauseQuitBtnText;
        public Button pauseLangButton;
        public Text pauseLangBtnText;
        public Button pauseTouchButton;
        public Text pauseTouchBtnText;

        [Header("Settings Panel")]
        public GameObject settingsPanel;
        public Text settingsTitleText;
        public Button bgmVolButton;
        public Text bgmVolBtnText;
        public Image bgmVolFillImg;
        public Button sfxVolButton;
        public Text sfxVolBtnText;
        public Image sfxVolFillImg;
        public Button voiceVolButton;
        public Text voiceVolBtnText;
        public Image voiceVolFillImg;
        public Button displayModeButton;
        public Text displayModeBtnText;
        public Button settingsTouchButton;
        public Text settingsTouchBtnText;
        public Button settingsBackButton;
        public Text settingsBackBtnText;
        public Button settingsCloseButton;

        [Header("Save Slots Panel (3 Persistent Slots)")]
        public GameObject saveSlotsPanel;
        public Text saveSlotsTitleText;
        public Text[] slotSummaryTexts;
        public Button[] slotSaveButtons;
        public Text[] slotSaveBtnTexts;
        public Button[] slotLoadButtons;
        public Text[] slotLoadBtnTexts;
        public Button[] slotDelButtons;
        public Text[] slotDelBtnTexts;
        public Button saveSlotsBackButton;
        public Text saveSlotsBackBtnText;
        public Button saveSlotsCloseButton;

        [Header("Shop Panel (V27)")]
        public GameObject shopPanel;
        public Text shopTitleText;
        public Text shopCrystalBalanceText;
        public Text shopItemNameText;
        public Text shopItemDescText;
        public Button shopBuyButton;
        public Text shopBuyBtnText;
        public Button shopCloseButton;
        public Button shopBackButton;
        public Text shopBackBtnText;

        [Header("Team Setup Panel (V28 — 3 Slots & 4 Full-Body Tachies)")]
        public GameObject teamPanel;
        public Text teamTitleText;
        public Text teamSubtitleText;
        public Text teamErrorText;
        public Image[] teamSlotTachies;
        public Image[] teamSlotBorders;
        public Text[] teamSlotHeaderTexts;
        public Text[] teamSlotNameTexts;
        public Button[] teamSlotSelectButtons;
        public Button[] teamSlotRemoveButtons;
        public Text[] teamSlotRemoveTexts;
        public Image[] teamFormTachies;
        public Image[] teamFormBorders;
        public Text[] teamFormNameTexts;
        public Text[] teamFormDescTexts;
        public Text[] teamFormStatusTexts;
        public Button[] teamFormButtons;
        public Button teamCloseButton;
        public Button teamBackButton;
        public Text teamBackBtnText;
        public TestCheatPanelView testCheatPanel;

        private int _selectedTeamSlot = 0;
        private float _teamErrorTimer = 0f;
        // Selectable team forms. XiaClassic is never listed (temporary
        // opening form); XiaWind is listed and selectable once bought.
        // Selectability itself is defined once in HeroPartyDirector.IsFormUnlocked.
        private static readonly CharacterFormId[] AllTeamForms =
        {
            CharacterFormId.LuoClassic,
            CharacterFormId.XiaWind,
            CharacterFormId.ZhuoNinja
        };

        [Header("Update Notice & Hot-Update Panel (V30)")]
        public GameObject updateNoticePanel;
        public Text noticeModalTitleText;
        public Text noticeVersionPillText;
        public Text noticeDateText;
        public Text noticeHeadingText;
        public Text noticeBodyText;
        public Text noticeStatusText;
        public Image noticeProgressFillImg;
        public Button noticeCheckButton;
        public Text noticeCheckBtnText;
        public Button noticePrimaryActionButton;
        public Text noticePrimaryActionBtnText;
        public Button noticeBackButton;
        public Text noticeBackBtnText;
        public Button noticeCloseButton;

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

        private bool _openedSubPanelFromPause;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            ApplyDisplayMode(SaveService.Data.fullscreen);
            WireEvents();
            Loc.OnLanguageChanged += RefreshAllLabels;
            if (HotUpdateService.Instance != null)
                HotUpdateService.Instance.OnStateChanged += RefreshUpdateNoticeUi;
            RefreshAllLabels();
            ShowTitleScreen();
            if (piaomiaoSplash != null)
            {
                piaomiaoSplash.PlaySplash(() =>
                {
                    // Seamless reveal of already-prepared Title Screen
                    if (titlePanel != null && titlePanel.activeSelf)
                        RefreshAllLabels();
                });
            }
        }

        public static void ApplyDisplayMode(bool fullscreen)
        {
            if (fullscreen)
            {
                int w = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
                int h = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            }
        }

        private void OnDestroy()
        {
            Loc.OnLanguageChanged -= RefreshAllLabels;
            if (HotUpdateService.Instance != null)
                HotUpdateService.Instance.OnStateChanged -= RefreshUpdateNoticeUi;
        }

        private void WireEvents()
        {
            startNewButton?.onClick.AddListener(OnClickNewGame);
            continueButton?.onClick.AddListener(OnClickContinue);
            titleSettingsButton?.onClick.AddListener(() => OpenSettings(fromPause: false));
            titleNoticeButton?.onClick.AddListener(() => OpenNotice(fromPause: false));
            titleSaveButton?.onClick.AddListener(() => OpenSaveSlots(fromPause: false));
            titleQuitButton?.onClick.AddListener(OnClickQuit);

            resumeButton?.onClick.AddListener(OnClickResume);
            pauseRestartButton?.onClick.AddListener(OnClickRestartGameplayDirect);
            pauseNoticeButton?.onClick.AddListener(() => OpenNotice(fromPause: true));
            pauseSettingsButton?.onClick.AddListener(() => OpenSettings(fromPause: true));
            pauseSaveButton?.onClick.AddListener(() => OpenSaveSlots(fromPause: true));
            pauseQuitButton?.onClick.AddListener(OnClickQuit);
            pauseBacklogButton?.onClick.AddListener(StoryBacklogView.Open);

            bgmVolButton?.onClick.AddListener(OnClickCycleBgmVolume);
            sfxVolButton?.onClick.AddListener(OnClickCycleSfxVolume);
            voiceVolButton?.onClick.AddListener(OnClickCycleVoiceVolume);
            displayModeButton?.onClick.AddListener(OnClickToggleDisplayMode);
            settingsTouchButton?.onClick.AddListener(OnClickToggleTouch);
            settingsBackButton?.onClick.AddListener(OnClickSubPanelBack);
            settingsCloseButton?.onClick.AddListener(OnClickSubPanelBack);

            saveSlotsBackButton?.onClick.AddListener(OnClickSubPanelBack);
            saveSlotsCloseButton?.onClick.AddListener(OnClickSubPanelBack);
            noticeCheckButton?.onClick.AddListener(OnClickCheckUpdate);
            noticePrimaryActionButton?.onClick.AddListener(OnClickPrimaryUpdateAction);
            noticeBackButton?.onClick.AddListener(OnClickSubPanelBack);
            noticeCloseButton?.onClick.AddListener(OnClickSubPanelBack);
            shopBuyButton?.onClick.AddListener(OnClickBuyXiaWind);
            shopCloseButton?.onClick.AddListener(CloseShop);
            shopBackButton?.onClick.AddListener(CloseShop);

            teamCloseButton?.onClick.AddListener(CloseTeam);
            teamBackButton?.onClick.AddListener(CloseTeam);
            for (int i = 0; i < 3; i++)
            {
                int si = i;
                if (teamSlotSelectButtons != null && i < teamSlotSelectButtons.Length && teamSlotSelectButtons[i] != null)
                    teamSlotSelectButtons[i].onClick.AddListener(() => OnClickTeamSlot(si));
                if (teamSlotRemoveButtons != null && i < teamSlotRemoveButtons.Length && teamSlotRemoveButtons[i] != null)
                    teamSlotRemoveButtons[i].onClick.AddListener(() => OnClickTeamRemoveSlot(si));
            }
            for (int i = 0; i < AllTeamForms.Length; i++)
            {
                CharacterFormId f = AllTeamForms[i];
                if (teamFormButtons != null && i < teamFormButtons.Length && teamFormButtons[i] != null)
                    teamFormButtons[i].onClick.AddListener(() => OnClickTeamFormCard(f));
            }
            for (int i = 0; i < 3; i++)
            {
                int slotIdx = i;
                if (slotSaveButtons != null && i < slotSaveButtons.Length && slotSaveButtons[i] != null)
                    slotSaveButtons[i].onClick.AddListener(() => OnClickSaveSlot(slotIdx));
                if (slotLoadButtons != null && i < slotLoadButtons.Length && slotLoadButtons[i] != null)
                    slotLoadButtons[i].onClick.AddListener(() => OnClickLoadSlot(slotIdx));
                if (slotDelButtons != null && i < slotDelButtons.Length && slotDelButtons[i] != null)
                    slotDelButtons[i].onClick.AddListener(() => OnClickDeleteSlot(slotIdx));
            }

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
                if (piaomiaoSplash != null && piaomiaoSplash.IsPlaying) return;
                if (openingCutscene != null && openingCutscene.IsPlaying) return;
                if (shopPanel != null && shopPanel.activeSelf)
                {
                    CloseShop();
                    return;
                }
                if (teamPanel != null && teamPanel.activeSelf)
                {
                    CloseTeam();
                    return;
                }
                if ((settingsPanel != null && settingsPanel.activeSelf) ||
                    (saveSlotsPanel != null && saveSlotsPanel.activeSelf) ||
                    (updateNoticePanel != null && updateNoticePanel.activeSelf))
                {
                    OnClickSubPanelBack();
                    return;
                }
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
            AudioDirector.Instance?.TransitionMusic(MusicState.TitleStory, 0.7f);

            var camRig = Chapter1StageDirector.Instance != null ? Chapter1StageDirector.Instance.cameraRig : null;
            if (camRig != null)
            {
                camRig.SetStageBounds(0f, StreetBounds.WorldLength);
                camRig.SnapToHero();
            }

            if (continueButton != null)
            {
                bool hasProgress = SaveService.Data.checkpointIndex > 0 || SaveService.HasAnySaveSlot();
                continueButton.gameObject.SetActive(hasProgress);
            }
            RefreshAllLabels();
        }

        public void OpenSettings(bool fromPause)
        {
            AudioDirector.Instance?.Play(SfxId.UiOpen);
            _openedSubPanelFromPause = fromPause;
            SetActivePanel(settingsPanel);
            RefreshAllLabels();
        }

        public void OpenSaveSlots(bool fromPause)
        {
            AudioDirector.Instance?.Play(SfxId.UiOpen);
            _openedSubPanelFromPause = fromPause;
            SetActivePanel(saveSlotsPanel);
            RefreshAllLabels();
        }

        public void OpenNotice(bool fromPause)
        {
            AudioDirector.Instance?.Play(SfxId.UiOpen);
            _openedSubPanelFromPause = fromPause;
            HotUpdateService.Instance?.MarkAnnouncementSeen();
            SetActivePanel(updateNoticePanel);
            RefreshAllLabels();
        }

        public void CloseNotice()
        {
            if (updateNoticePanel != null && updateNoticePanel.activeSelf)
                OnClickSubPanelBack();
        }

        public void OnClickCheckUpdate()
        {
            AudioDirector.Instance?.Play(SfxId.UiClick);
            HotUpdateService.Instance?.CheckForUpdates(silent: false);
            RefreshUpdateNoticeUi();
        }

        public void OnClickPrimaryUpdateAction()
        {
            var hu = HotUpdateService.Instance;
            if (hu == null) return;
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            if (hu.HasClientUpgradeAvailable)
                hu.OpenClientUpgradeDownload();
            else if (hu.HasHotPatchAvailable)
                hu.DownloadAndApplyHotPatch();
        }

        public void OpenShop()
        {
            AudioDirector.Instance?.Play(SfxId.UiOpen);
            if (hudRoot != null) hudRoot.SetActive(false);
            if (touchControls != null && touchControls.touchLayerRoot != null)
                touchControls.touchLayerRoot.SetActive(false);
            SetActivePanel(shopPanel);
            GameFeelDirector.Instance?.SetMenuPause(true);
            Chapter1StageDirector.Instance?.NotifyShopOpened();
            RefreshAllLabels();
        }

        public void CloseShop()
        {
            AudioDirector.Instance?.Play(SfxId.UiCancel);
            SetActivePanel(null);
            if (hudRoot != null) hudRoot.SetActive(true);
            GameFeelDirector.Instance?.SetMenuPause(false);
            AudioDirector.Instance?.TransitionMusic(MusicState.TitleStory, 0.7f);
            InputIntentSource.Instance?.SetCursorRevealed(false);
            touchControls?.RefreshVisibility();
            Chapter1StageDirector.Instance?.NotifyShopClosed();
            RefreshAllLabels();
        }

        public void OpenTeam()
        {
            AudioDirector.Instance?.Play(SfxId.UiOpen);
            if (hudRoot != null) hudRoot.SetActive(false);
            if (touchControls != null && touchControls.touchLayerRoot != null)
                touchControls.touchLayerRoot.SetActive(false);
            // Preselect the first empty slot (deploy target), else active slot.
            _selectedTeamSlot = 0;
            var partyForTeam = HeroPartyDirector.Instance;
            if (partyForTeam != null)
            {
                _selectedTeamSlot = Mathf.Clamp(partyForTeam.ActiveSlotIndex, 0, 2);
                for (int i = 0; i < 3; i++)
                    if (partyForTeam.PartySlots[i] == CharacterFormId.None) { _selectedTeamSlot = i; break; }
            }
            if (teamErrorText != null) teamErrorText.text = "";
            _teamErrorTimer = 0f;
            SetActivePanel(teamPanel);
            GameFeelDirector.Instance?.SetMenuPause(true);
            RefreshTeamModal();
        }

        public void CloseTeam()
        {
            AudioDirector.Instance?.Play(SfxId.UiCancel);
            SetActivePanel(null);
            if (hudRoot != null) hudRoot.SetActive(true);
            GameFeelDirector.Instance?.SetMenuPause(false);
            AudioDirector.Instance?.TransitionMusic(MusicState.TitleStory, 0.7f);
            InputIntentSource.Instance?.SetCursorRevealed(false);
            touchControls?.RefreshVisibility();
            Chapter1StageDirector.Instance?.NotifyTeamModalClosed();
            RefreshAllLabels();
        }

        public void PrepareForDebugJump()
        {
            SetActivePanel(null);
            if (hudRoot != null) hudRoot.SetActive(true);
            GameFeelDirector.Instance?.SetMenuPause(false);
            AudioDirector.Instance?.TransitionMusic(MusicState.TitleStory, 0.7f);
            touchControls?.RefreshVisibility();
        }

        public void OnClickTeamSlot(int slotIdx)
        {
            _selectedTeamSlot = Mathf.Clamp(slotIdx, 0, 2);
            AudioDirector.Instance?.Play(SfxId.UiClick);
            if (teamErrorText != null) teamErrorText.text = "";
            RefreshTeamModal();
        }

        public void OnClickTeamRemoveSlot(int slotIdx)
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;
            if (party.TryAssignFormToSlot(slotIdx, CharacterFormId.None, out string errKey))
            {
                AudioDirector.Instance?.Play(SfxId.UiCancel);
                if (teamErrorText != null) teamErrorText.text = "";
            }
            else
            {
                ShowTeamError(Loc.Get(errKey));
            }
            RefreshTeamModal();
        }

        public void OnClickTeamFormCard(CharacterFormId form)
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;
            if (party.TryAssignFormToSlot(_selectedTeamSlot, form, out string errKey))
            {
                AudioDirector.Instance?.Play(SfxId.UiClick);
                if (teamErrorText != null) teamErrorText.text = "";
            }
            else
            {
                ShowTeamError(Loc.Get(errKey));
            }
            RefreshTeamModal();
        }

        private void ShowTeamError(string msg)
        {
            AudioDirector.Instance?.Play(SfxId.UiCancel);
            if (teamErrorText != null)
            {
                teamErrorText.text = msg;
                _teamErrorTimer = 2.8f;
            }
        }

        public Sprite[] formTachieSprites; // indexed by (int)CharacterFormId (1..4)

        private void RefreshTeamModal()
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;

            SetText(teamTitleText, Loc.Get("team_title"));
            SetText(teamSubtitleText, Loc.Get("team_subtitle"));
            SetText(teamBackBtnText, Loc.Get("btn_back"));

            Color selGold = new Color(0.96f, 0.84f, 0.44f, 1f);
            Color idleSlate = new Color(0.55f, 0.62f, 0.74f, 0.55f);

            for (int i = 0; i < 3; i++)
            {
                CharacterFormId f = party.PartySlots[i];
                bool occupied = f != CharacterFormId.None;
                if (teamSlotHeaderTexts != null && i < teamSlotHeaderTexts.Length)
                    SetText(teamSlotHeaderTexts[i], string.Format(Loc.Get("team_slot_lbl"), i + 1));
                if (teamSlotBorders != null && i < teamSlotBorders.Length && teamSlotBorders[i] != null)
                    teamSlotBorders[i].color = i == _selectedTeamSlot ? selGold : idleSlate;
                if (teamSlotTachies != null && i < teamSlotTachies.Length && teamSlotTachies[i] != null)
                {
                    Sprite sp = occupied ? GetTachieSprite(f) : null;
                    teamSlotTachies[i].sprite = sp;
                    teamSlotTachies[i].enabled = sp != null;
                }
                if (teamSlotNameTexts != null && i < teamSlotNameTexts.Length)
                    SetText(teamSlotNameTexts[i], occupied ? Loc.Get(CharacterFormMeta.GetFormNameKey(f)) : Loc.Get("team_empty"));
                if (teamSlotRemoveButtons != null && i < teamSlotRemoveButtons.Length && teamSlotRemoveButtons[i] != null)
                    teamSlotRemoveButtons[i].gameObject.SetActive(occupied);
                if (teamSlotRemoveTexts != null && i < teamSlotRemoveTexts.Length)
                    SetText(teamSlotRemoveTexts[i], Loc.Get("team_remove"));
            }

            for (int i = 0; i < AllTeamForms.Length; i++)
            {
                CharacterFormId f = AllTeamForms[i];
                bool unlocked = party.IsFormUnlocked(f);
                int deployedAt = party.FindSlotOfForm(f);
                bool isDeployed = deployedAt >= 0;

                if (teamFormTachies != null && i < teamFormTachies.Length && teamFormTachies[i] != null)
                {
                    teamFormTachies[i].sprite = GetTachieSprite(f);
                    teamFormTachies[i].color = unlocked ? Color.white : new Color(0.32f, 0.36f, 0.42f, 0.85f);
                }
                if (teamFormNameTexts != null && i < teamFormNameTexts.Length)
                    SetText(teamFormNameTexts[i], Loc.Get(CharacterFormMeta.GetFormNameKey(f)));
                if (teamFormDescTexts != null && i < teamFormDescTexts.Length)
                    SetText(teamFormDescTexts[i], Loc.Get(CharacterFormMeta.GetFormDescKey(f)));
                if (teamFormStatusTexts != null && i < teamFormStatusTexts.Length && teamFormStatusTexts[i] != null)
                {
                    if (!unlocked)
                    {
                        teamFormStatusTexts[i].text = Loc.Get("team_locked");
                        teamFormStatusTexts[i].color = new Color(0.66f, 0.70f, 0.78f, 0.85f);
                    }
                    else if (isDeployed)
                    {
                        teamFormStatusTexts[i].text = $"{Loc.Get("team_deployed")} · {deployedAt + 1}";
                        teamFormStatusTexts[i].color = new Color(0.45f, 0.96f, 0.72f, 1f);
                    }
                    else
                    {
                        teamFormStatusTexts[i].text = Loc.Get("team_click_assign");
                        teamFormStatusTexts[i].color = selGold;
                    }
                }
                if (teamFormBorders != null && i < teamFormBorders.Length && teamFormBorders[i] != null)
                    teamFormBorders[i].color = isDeployed ? new Color(0.45f, 0.94f, 0.72f, 0.95f) : (unlocked ? selGold : idleSlate);
                if (teamFormButtons != null && i < teamFormButtons.Length && teamFormButtons[i] != null)
                    teamFormButtons[i].interactable = unlocked;
            }
        }

        private Sprite GetTachieSprite(CharacterFormId form)
        {
            int idx = (int)form;
            if (formTachieSprites != null && idx >= 0 && idx < formTachieSprites.Length)
                return formTachieSprites[idx];
            return null;
        }

        public void OnClickBuyXiaWind()
        {
            var party = HeroPartyDirector.Instance;
            if (party != null && party.TryPurchaseXiaWind())
            {
                AudioDirector.Instance?.Play(SfxId.Coin);
                RefreshAllLabels();
            }
            else
                AudioDirector.Instance?.Play(SfxId.UiCancel);
        }

        private void LateUpdate()
        {
            if (_teamErrorTimer > 0f)
            {
                _teamErrorTimer -= Time.unscaledDeltaTime;
                if (_teamErrorTimer <= 0f && teamErrorText != null)
                    teamErrorText.text = "";
            }
            Cursor.lockState = CursorLockMode.None;
            bool anyModalOpen = (titlePanel != null && titlePanel.activeSelf)
                                || (pausePanel != null && pausePanel.activeSelf)
                                || (settingsPanel != null && settingsPanel.activeSelf)
                                || (saveSlotsPanel != null && saveSlotsPanel.activeSelf)
                                || (updateNoticePanel != null && updateNoticePanel.activeSelf)
                                || (shopPanel != null && shopPanel.activeSelf)
                                || (teamPanel != null && teamPanel.activeSelf)
                                || (testCheatPanel != null && testCheatPanel.IsDrawerOpen)
                                || (defeatPanel != null && defeatPanel.activeSelf)
                                || (victoryPanel != null && victoryPanel.activeSelf);
            bool cutPlaying = openingCutscene != null && openingCutscene.IsPlaying;
            bool splashPlaying = piaomiaoSplash != null && piaomiaoSplash.IsPlaying;
            bool mandDlg = DialogueBannerView.Instance != null && DialogueBannerView.Instance.IsMandatoryDialogueActive;
            bool touchOn = touchControls != null && touchControls.touchLayerRoot != null && touchControls.touchLayerRoot.activeSelf;
            bool altReveal = InputIntentSource.Instance != null && InputIntentSource.Instance.IsCursorRevealed;
            Cursor.visible = anyModalOpen || cutPlaying || splashPlaying || mandDlg || touchOn || altReveal;
        }

        public void OnClickSubPanelBack()
        {
            AudioDirector.Instance?.Play(SfxId.UiCancel);
            if (_openedSubPanelFromPause)
            {
                SetActivePanel(pausePanel);
            }
            else
            {
                SetActivePanel(titlePanel);
                if (continueButton != null)
                {
                    bool hasProgress = SaveService.Data.checkpointIndex > 0 || SaveService.HasAnySaveSlot();
                    continueButton.gameObject.SetActive(hasProgress);
                }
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
            AudioDirector.Instance?.TransitionMusic(MusicState.TitleStory, 0.7f);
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
            if (SaveService.Data.checkpointIndex <= 0 && SaveService.HasAnySaveSlot())
            {
                int idx = SaveService.FindFirstOccupiedSlot();
                if (idx >= 0)
                {
                    OnClickLoadSlot(idx);
                    return;
                }
            }
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            SetActivePanel(null);
            if (hudRoot != null) hudRoot.SetActive(true);
            touchControls?.RefreshVisibility();
            Chapter1StageDirector.Instance?.ContinueFromCheckpoint();
        }

        public void ShowPauseScreen()
        {
            AudioDirector.Instance?.Play(SfxId.UiCancel);
            if (hudRoot != null) hudRoot.SetActive(false);
            if (touchControls != null && touchControls.touchLayerRoot != null)
                touchControls.touchLayerRoot.SetActive(false);
            SetActivePanel(pausePanel);
            GameFeelDirector.Instance?.SetMenuPause(true);
            RefreshAllLabels();
        }

        public void OnClickResume()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            SetActivePanel(null);
            if (hudRoot != null) hudRoot.SetActive(true);
            GameFeelDirector.Instance?.SetMenuPause(false);
            AudioDirector.Instance?.TransitionMusic(MusicState.TitleStory, 0.7f);
            touchControls?.RefreshVisibility();
        }

        public void OnClickSaveSlot(int index)
        {
            var stage = Chapter1StageDirector.Instance;
            if (!_openedSubPanelFromPause || stage == null) return;
            var entry = stage.CaptureCurrentSlot();
            SaveService.SaveSlot(index, entry);
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            RefreshSaveSlotRows();
        }

        public void OnClickLoadSlot(int index)
        {
            var slot = SaveService.GetSlot(index);
            if (slot == null || !slot.occupied) return;
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            SetActivePanel(null);
            if (hudRoot != null) hudRoot.SetActive(true);
            touchControls?.RefreshVisibility();
            Chapter1StageDirector.Instance?.LoadFromSaveSlot(slot);
        }

        public void OnClickDeleteSlot(int index)
        {
            SaveService.DeleteSlot(index);
            AudioDirector.Instance?.Play(SfxId.UiCancel);
            RefreshSaveSlotRows();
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
            AudioDirector.Instance?.TransitionMusic(MusicState.Victory, 0.5f);
            var winner = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHeroId : HeroId.Luo;
            AudioDirector.Instance?.PlayBattleVoice(
                $"voice_{(winner == HeroId.Luo ? "luo" : winner == HeroId.Zhuo ? "zhuo" : "xia")}_win", 2);
            SetActivePanel(victoryPanel);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            RefreshAllLabels();
        }

        private void OnClickCycleBgmVolume()
        {
            float next = StepVolumeDown(SaveService.Data.bgmVolume);
            SaveService.SetBgmVolume(next);
            AudioDirector.Instance?.ApplyVolumeSettings();
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            RefreshAllLabels();
        }

        private void OnClickCycleSfxVolume()
        {
            float next = StepVolumeDown(SaveService.Data.sfxVolume);
            SaveService.SetSfxVolume(next);
            AudioDirector.Instance?.ApplyVolumeSettings();
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            RefreshAllLabels();
        }

        private void OnClickCycleVoiceVolume()
        {
            float next = StepVolumeDown(SaveService.Data.voiceVolume);
            SaveService.SetVoiceVolume(next);
            AudioDirector.Instance?.ApplyVolumeSettings();
            AudioDirector.Instance?.PlayBattleVoice("voice_luo_switch", 3);
            RefreshAllLabels();
        }

        private static float StepVolumeDown(float cur)
        {
            if (cur > 0.85f) return 0.75f;
            if (cur > 0.60f) return 0.50f;
            if (cur > 0.35f) return 0.25f;
            if (cur > 0.10f) return 0.0f;
            return 1.0f;
        }

        private void OnClickToggleDisplayMode()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            bool next = !SaveService.Data.fullscreen;
            SaveService.SetFullscreen(next);
            ApplyDisplayMode(next);
            RefreshAllLabels();
        }

        private void OnClickToggleTouch()
        {
            AudioDirector.Instance?.Play(SfxId.UiConfirm);
            bool next = !SaveService.Data.showTouchOnDesktop;
            SaveService.SetShowTouchOnDesktop(next);
            if ((titlePanel == null || !titlePanel.activeSelf) &&
                (settingsPanel == null || !settingsPanel.activeSelf || _openedSubPanelFromPause))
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
            if (settingsPanel != null) settingsPanel.SetActive(target == settingsPanel);
            if (saveSlotsPanel != null) saveSlotsPanel.SetActive(target == saveSlotsPanel);
            if (updateNoticePanel != null) updateNoticePanel.SetActive(target == updateNoticePanel);
            if (shopPanel != null) shopPanel.SetActive(target == shopPanel);
            if (teamPanel != null) teamPanel.SetActive(target == teamPanel);
            if (defeatPanel != null) defeatPanel.SetActive(target == defeatPanel);
            if (victoryPanel != null) victoryPanel.SetActive(target == victoryPanel);
        }

        private void RefreshSaveSlotRows()
        {
            for (int i = 0; i < 3; i++)
            {
                var slot = SaveService.GetSlot(i);
                bool occ = slot != null && slot.occupied;

                if (slotSummaryTexts != null && i < slotSummaryTexts.Length && slotSummaryTexts[i] != null)
                {
                    if (occ)
                    {
                        HeroId hid = slot.activeHeroId == (int)HeroId.Luo ? HeroId.Luo : HeroId.Xia;
                        int hp = Mathf.CeilToInt(hid == HeroId.Luo ? slot.luoHp : slot.xiaHp);
                        slotSummaryTexts[i].text = $"存档 {i + 1}  ·  {slot.locationLabel}\n{Loc.HeroName(hid)}  HP {hp}  ·  {slot.timestamp}";
                    }
                    else
                    {
                        slotSummaryTexts[i].text = $"存档 {i + 1}  ·  {Loc.Get("slot_empty")}";
                    }
                }

                if (slotSaveButtons != null && i < slotSaveButtons.Length && slotSaveButtons[i] != null)
                    slotSaveButtons[i].gameObject.SetActive(_openedSubPanelFromPause);
                if (slotSaveBtnTexts != null && i < slotSaveBtnTexts.Length && slotSaveBtnTexts[i] != null)
                    slotSaveBtnTexts[i].text = Loc.Get("btn_slot_save");

                if (slotLoadButtons != null && i < slotLoadButtons.Length && slotLoadButtons[i] != null)
                    slotLoadButtons[i].interactable = occ;
                if (slotLoadBtnTexts != null && i < slotLoadBtnTexts.Length && slotLoadBtnTexts[i] != null)
                {
                    slotLoadBtnTexts[i].text = Loc.Get("btn_slot_load");
                    slotLoadBtnTexts[i].color = occ
                        ? new Color(0.36f, 0.87f, 0.99f, 1f)
                        : new Color(0.55f, 0.62f, 0.72f, 0.48f);
                }

                if (slotDelButtons != null && i < slotDelButtons.Length && slotDelButtons[i] != null)
                    slotDelButtons[i].interactable = occ;
                if (slotDelBtnTexts != null && i < slotDelBtnTexts.Length && slotDelBtnTexts[i] != null)
                {
                    slotDelBtnTexts[i].text = Loc.Get("btn_slot_del");
                    slotDelBtnTexts[i].color = occ
                        ? new Color(0.96f, 0.60f, 0.56f, 1f)
                        : new Color(0.68f, 0.54f, 0.54f, 0.45f);
                }
            }
        }

        public void RefreshAllLabels()
        {
            bool touchOn = Application.isMobilePlatform || SaveService.Data.showTouchOnDesktop;
            string touchLabel = Loc.Get(touchOn ? "btn_touch_on" : "btn_touch_off");
            bool isFull = SaveService.Data.fullscreen;

            SetText(titleMainText, Loc.Get("game_title"));
            string sub = Loc.Get("game_subtitle");
            if (titleSubText != null)
            {
                titleSubText.text = sub;
                titleSubText.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            }
            SetText(startNewBtnText, Loc.Get("btn_start"));
            SetText(continueBtnText, Loc.Get("btn_continue"));
            SetText(titleSettingsBtnText, Loc.Get("btn_settings"));
            SetText(titleNoticeBtnText, Loc.Get("btn_notice"));
            SetText(titleSaveBtnText, Loc.Get("btn_saves"));
            SetText(titleQuitBtnText, Loc.Get("btn_quit"));

            SetText(pauseTitleText, Loc.Get("pause_title"));
            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                bool isLuo = party.ActiveHeroId == HeroId.Luo;
                if (pauseHeroPortraitImg != null)
                    pauseHeroPortraitImg.sprite = isLuo
                        ? ((party.IsLuoRedHot && luoRagePortrait != null) ? luoRagePortrait : luoPortrait)
                        : xiaPortrait;
                SetText(pauseHeroNameText, Loc.HeroName(party.ActiveHeroId, party.IsActiveHeroTransformed));
            }
            var stage = Chapter1StageDirector.Instance;
            if (stage != null)
                SetText(pauseLocationText, Loc.Get(stage.InExteriorGateZone ? "loc_gate_out" : "loc_village_in"));
            SetText(resumeBtnText, Loc.Get("btn_resume"));
            SetText(pauseRestartBtnText, Loc.Get("btn_restart"));
            SetText(pauseNoticeBtnText, Loc.Get("btn_notice"));
            SetText(pauseSettingsBtnText, Loc.Get("btn_settings"));
            SetText(pauseSaveBtnText, Loc.Get("btn_saves"));
            SetText(pauseQuitBtnText, Loc.Get("btn_quit"));

            SetText(settingsTitleText, Loc.Get("settings_title"));
            int bgmPct = Mathf.RoundToInt(SaveService.Data.bgmVolume * 100f);
            int sfxPct = Mathf.RoundToInt(SaveService.Data.sfxVolume * 100f);
            int voicePct = Mathf.RoundToInt(SaveService.Data.voiceVolume * 100f);
            SetText(bgmVolBtnText, $"{bgmPct}%");
            SetText(sfxVolBtnText, $"{sfxPct}%");
            SetText(voiceVolBtnText, $"{voicePct}%");
            if (bgmVolFillImg != null) bgmVolFillImg.fillAmount = Mathf.Clamp01(SaveService.Data.bgmVolume);
            if (sfxVolFillImg != null) sfxVolFillImg.fillAmount = Mathf.Clamp01(SaveService.Data.sfxVolume);
            if (voiceVolFillImg != null) voiceVolFillImg.fillAmount = Mathf.Clamp01(SaveService.Data.voiceVolume);
            SetText(displayModeBtnText, Loc.IsZh ? (isFull ? "全屏" : "窗口") : (isFull ? "FULLSCREEN" : "WINDOWED"));
            SetText(settingsTouchBtnText, Loc.IsZh ? (touchOn ? "开启" : "关闭") : (touchOn ? "ON" : "OFF"));
            SetText(settingsBackBtnText, Loc.Get("btn_back"));

            SetText(saveSlotsTitleText, Loc.Get("saves_title"));
            SetText(saveSlotsBackBtnText, Loc.Get("btn_back"));
            RefreshSaveSlotRows();

            SetText(shopTitleText, Loc.Get("shop_title"));
            SetText(shopBackBtnText, Loc.Get("btn_back"));
            int cryBal = party != null ? party.MagicCrystals : 0;
            SetText(shopCrystalBalanceText, cryBal.ToString());
            SetText(shopItemNameText, Loc.Get("shop_item_xia_wind_name"));
            SetText(shopItemDescText, Loc.Get("shop_item_xia_wind_desc"));
            bool ownedWind = party != null && party.XiaWindUnlocked;
            if (shopBuyButton != null)
                shopBuyButton.interactable = !ownedWind && cryBal >= 100;
            SetText(shopBuyBtnText, ownedWind
                ? Loc.Get("shop_btn_owned")
                : (cryBal >= 100 ? Loc.Get("shop_btn_buy") : Loc.Get("shop_btn_not_enough")));

            SetText(defeatTitleText, Loc.Get("defeat_title"));
            SetText(respawnBellBtnText, Loc.Get("btn_respawn"));
            SetText(defeatRestartBtnText, Loc.Get("btn_restart"));

            SetText(victoryTitleText, Loc.Get("victory_title"));
            SetText(victoryDescText, Loc.Get("victory_desc"));
            SetText(victoryReplayBtnText, Loc.Get("btn_restart"));

            RefreshUpdateNoticeUi();
        }

        private void RefreshUpdateNoticeUi()
        {
            var hu = HotUpdateService.Instance;
            string clientVer = hu != null ? hu.ClientVersion : Application.version;
            int contentVer = hu != null ? hu.AppliedContentVersion : 1;

            SetText(titleVersionText, $"v{clientVer} · r{contentVer}");
            if (titleNoticeUnreadDot != null)
                titleNoticeUnreadDot.gameObject.SetActive(hu != null && (hu.HasUnreadAnnouncement || hu.HasHotPatchAvailable || hu.HasClientUpgradeAvailable));

            SetText(noticeModalTitleText, Loc.Get("notice_title"));
            SetText(noticeVersionPillText, $"v{clientVer} · r{contentVer}");
            SetText(noticeHeadingText, hu != null ? hu.CurrentAnnouncementTitle : "v0.03 更新公告");
            SetText(noticeDateText, hu != null ? hu.CurrentAnnouncementDate : "");
            SetText(noticeBodyText, hu != null ? hu.CurrentAnnouncementBody : "");
            if (noticeBodyText != null)
            {
                // Avoid Unity legacy UI Text putting a space after "2." at line break by using explicit full-width/no-wrap markers
                noticeBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
                noticeBodyText.verticalOverflow = VerticalWrapMode.Truncate;
                noticeBodyText.fontSize = 19;
                noticeBodyText.lineSpacing = 1.28f;
            }
            SetText(noticeStatusText, hu != null ? hu.StatusMessage : Loc.Get("notice_repo_unconfigured"));
            if (noticeProgressFillImg != null)
                noticeProgressFillImg.fillAmount = hu != null ? Mathf.Clamp01(hu.Progress) : 0f;

            SetText(noticeCheckBtnText, Loc.Get("btn_check_update"));
            SetText(noticeBackBtnText, Loc.Get("btn_back"));
            if (noticeCheckButton != null)
                noticeCheckButton.interactable = hu == null || !hu.IsBusy;

            bool showPrimary = hu != null && (hu.HasClientUpgradeAvailable || hu.HasHotPatchAvailable);
            if (noticePrimaryActionButton != null)
            {
                noticePrimaryActionButton.gameObject.SetActive(showPrimary);
                noticePrimaryActionButton.interactable = showPrimary && !hu.IsBusy;
            }
            if (showPrimary)
            {
                SetText(noticePrimaryActionBtnText,
                    hu.HasClientUpgradeAvailable ? Loc.Get("btn_download_client") : Loc.Get("btn_apply_hotpatch"));
            }
        }

        private static void SetText(Text t, string val)
        {
            if (t != null) t.text = val;
        }
    }
}
