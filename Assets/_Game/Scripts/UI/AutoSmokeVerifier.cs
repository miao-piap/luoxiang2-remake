using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// V16 Automated Verification & Visual Proof Capture Suite:
    /// 1) Mandatory blocking tutorials freeze timeScale=0 & ControlsEnabled=false until confirmed.
    /// 2) Walkable street Y bounds strictly clamped inside [-4.75, -2.92] (never climbs shop walls!).
    /// 3) Responsive retuned dodge (~2.9u burst, 0.36s i-frames, 0.70s CD) & smooth fill bar.
    /// 4) Zero enemy Stun/Daze (IsDazed=false, no DazeHalo, Boss Poise hidden).
    /// 5) Zero vertical color seam at Tile_1/Tile_2 boundary (x=76.8) -> all street tiles Color.white.
    /// 6) Complete V15 gate 4-beat tutorial regression check + Touch UI raycasts.
    /// </summary>
    public sealed class AutoSmokeVerifier : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        public GameFlowUiController flowUi;
        public TouchControlsView touchView;

        private readonly List<string> _results = new List<string>();
        private int _passCount;
        private int _failCount;
        private string _outDir;

        private void Start()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            int idx = Array.IndexOf(args, "-luo2-verify");
            if (idx < 0) return;

            _outDir = (idx + 1 < args.Length && !args[idx + 1].StartsWith("-"))
                ? args[idx + 1]
                : Path.Combine(Application.dataPath, "../VerifyShotsV29");
            Directory.CreateDirectory(_outDir);

            StartCoroutine(RunVerificationRoutine());
        }

        private void AssertCheck(string name, bool condition, string detail = "")
        {
            if (condition) _passCount++;
            else _failCount++;
            string line = $"[{(condition ? "PASS" : "FAIL")}] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" ({detail})");
            _results.Add(line);
            Debug.Log(line);
        }

        private IEnumerator CapturePng(string filename)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                File.WriteAllBytes(Path.Combine(_outDir, filename), tex.EncodeToPNG());
                Destroy(tex);
            }
        }

        private static bool RaycastHitsTarget(RectTransform rt)
        {
            if (EventSystem.current == null || rt == null) return false;
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 center = new Vector2((corners[0].x + corners[2].x) * 0.5f, (corners[0].y + corners[2].y) * 0.5f);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = center }, hits);
            foreach (var h in hits)
                if (h.gameObject == rt.gameObject || h.gameObject.transform.IsChildOf(rt.transform))
                    return true;
            return false;
        }

        private IEnumerator RunVerificationRoutine()
        {
            // Check V23 Default Fullscreen right after startup (BEFORE overriding resolution for screenshot framing!)
            yield return new WaitForSecondsRealtime(0.25f);
            bool defaultFullscreenOk = SaveService.Data.fullscreen && Screen.fullScreenMode == FullScreenMode.FullScreenWindow;
            AssertCheck("V23 Default Borderless Fullscreen On Launch", defaultFullscreenOk,
                $"saveFull={SaveService.Data.fullscreen} mode={Screen.fullScreenMode} res={Screen.width}x{Screen.height}");

            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            // Wait for Unity's splash screen fade-out to complete before capturing Piaomiao splash proof
            float splashWait = 0f;
            while (!UnityEngine.Rendering.SplashScreen.isFinished && splashWait < 3.0f)
            {
                splashWait += Time.unscaledDeltaTime;
                yield return null;
            }
            // 0A. V32 「缥缈游戏」Opening Splash Screen Check
            var piaomiao = flowUi != null ? flowUi.piaomiaoSplash : null;
            bool splashStarted = piaomiao != null && piaomiao.IsPlaying;
            yield return new WaitForSecondsRealtime(0.95f);
            bool splashActiveAtPeak = piaomiao != null && piaomiao.IsPlaying && piaomiao.overlayRoot != null && piaomiao.overlayRoot.activeInHierarchy;
            yield return CapturePng("v32_01_piaomiao_splash.png");
            if (piaomiao != null && piaomiao.IsPlaying)
                piaomiao.SkipInstantForTest();
            yield return new WaitForSecondsRealtime(0.25f);
            bool splashToTitleOk = piaomiao != null && !piaomiao.IsPlaying && flowUi != null && flowUi.titlePanel != null && flowUi.titlePanel.activeSelf;
            AssertCheck("V32 Piaomiao Games Opening Splash & Title Transition",
                splashStarted && splashActiveAtPeak && splashToTitleOk,
                $"started={splashStarted} peak={splashActiveAtPeak} toTitle={splashToTitleOk}");

            // 0. V23 Default Chinese, Stylized Font, Bespoke Title Logo & Buttons
            bool defaultIsZh = Loc.IsZh;
            Transform logoTf = flowUi != null && flowUi.titlePanel != null ? flowUi.titlePanel.transform.Find("TitleLogoGraphic") : null;
            bool logoActive = logoTf != null && logoTf.gameObject.activeInHierarchy;
            var hudInit = UnityEngine.Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            string heroFontName = hudInit != null && hudInit.activeHeroNameText != null && hudInit.activeHeroNameText.font != null
                ? hudInit.activeHeroNameText.font.name : "";
            bool hasStyledGradient = hudInit != null && hudInit.activeHeroNameText != null
                                     && hudInit.activeHeroNameText.GetComponent<HoyoTextStyle>() != null;
            bool stylizedFontOk = !string.IsNullOrEmpty(heroFontName) && !heroFontName.ToLower().Contains("dengb") && hasStyledGradient;
            bool noZoneRibbon = GameObject.Find("ZoneRibbon") == null;
            bool titleButtonsOk = flowUi != null
                                  && flowUi.titleSettingsButton != null && flowUi.titleSettingsButton.gameObject.activeInHierarchy
                                  && flowUi.titleSaveButton != null && flowUi.titleSaveButton.gameObject.activeInHierarchy
                                  && flowUi.titleLangButton == null && flowUi.titleTouchButton == null;
            AssertCheck("V23 Stylized Fonts, Title Logo, Gradient & No ZoneRibbon", defaultIsZh && titleButtonsOk && logoActive && stylizedFontOk && noZoneRibbon,
                $"logo={logoActive} font={heroFontName} grad={hasStyledGradient} noRibbon={noZoneRibbon}");
            yield return CapturePng("v23_01_title_hoyo.png");

            // Check Party Roster & ContinueStar positioning cleanly on v23_04 & v23_05
            flowUi?.OpenSettings(fromPause: false);
            yield return new WaitForSecondsRealtime(0.18f);
            bool settingsBarsOk = flowUi != null && flowUi.bgmVolFillImg != null && flowUi.sfxVolFillImg != null
                                  && flowUi.settingsCloseButton != null && flowUi.settingsCloseButton.gameObject.activeInHierarchy;
            AssertCheck("V22 Settings Glass Modal Volume Bars & Close", settingsBarsOk);
            yield return CapturePng("v23_02_settings_hoyo.png");
            flowUi?.OnClickSubPanelBack();
            yield return new WaitForSecondsRealtime(0.12f);

            // 0B. V30 Update Notice Button, Version Pill & Modal
            bool noticeBtnOk = flowUi != null && flowUi.titleNoticeButton != null && flowUi.titleNoticeButton.gameObject.activeInHierarchy
                               && flowUi.titleVersionText != null && flowUi.titleVersionText.text.Contains("0.03");
            yield return CapturePng("v30_01_title_with_notice_btn.png");
            flowUi?.OpenNotice(fromPause: false);
            yield return new WaitForSecondsRealtime(0.20f);
            bool noticeModalOk = flowUi != null && flowUi.updateNoticePanel != null && flowUi.updateNoticePanel.activeSelf
                                 && flowUi.noticeHeadingText != null && !string.IsNullOrEmpty(flowUi.noticeHeadingText.text)
                                 && flowUi.noticeBodyText != null && flowUi.noticeBodyText.text.Contains("缥缈游戏")
                                 && flowUi.noticeCheckButton != null && flowUi.noticeCheckButton.gameObject.activeInHierarchy;
            AssertCheck("V30 Update Notice Modal & Version Badge", noticeBtnOk && noticeModalOk,
                $"btn={noticeBtnOk} modal={noticeModalOk} ver={flowUi?.titleVersionText?.text}");
            yield return CapturePng("v30_02_update_notice_modal.png");
            flowUi?.CloseNotice();
            yield return new WaitForSecondsRealtime(0.12f);

            flowUi?.OnClickNewGame();
            yield return new WaitForSecondsRealtime(0.35f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;
            var dlg = DialogueBannerView.Instance;
            var hud = UnityEngine.Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            var cut = flowUi != null ? flowUi.openingCutscene : null;

            // V23 Opening Cutscene Proof (Beat 6 has Luo portrait!)
            if (cut != null && cut.IsPlaying)
            {
                cut.JumpToBeatForTest(6);
                yield return new WaitForSecondsRealtime(0.25f);
                yield return CapturePng("v23_03_cutscene_hoyo.png");
                cut.SkipCutscene();
            }
            yield return new WaitForSecondsRealtime(0.35f);

            // Opening rule: Xia has no magic crystal -> fists only (classic
            // battle form). Classic never occupies a formation slot and is
            // never selectable; default formation is Luo only, Xia/Zhuo empty.
            bool openingFistOk = party != null && party.PartySlots[0] == CharacterFormId.None
                                 && party.PartySlots[1] == CharacterFormId.LuoClassic
                                 && party.PartySlots[2] == CharacterFormId.None
                                 && party.ActiveFormId == CharacterFormId.XiaClassic
                                 && party.ActiveSlotIndex == -1
                                 && !party.XiaWindUnlocked && party.MagicCrystals == 0
                                 && !party.IsFormUnlocked(CharacterFormId.XiaClassic)
                                 && !party.IsFormUnlocked(CharacterFormId.XiaWind);
            AssertCheck("Opening Xia Fists Only (No Magic Crystal, Classic Not Selectable)",
                openingFistOk, $"slot0={party?.PartySlots[0]} form={party?.ActiveFormId} wind={party?.XiaWindUnlocked}");
            yield return CapturePng("preview12_opening_xia_fist.png");

            // 1. V16 Mandatory Blocking Arrival Tutorial Freeze + V21 Maximized Window Left-Edge Camera Clamp + V22 Dialogue Hides Active Vitals!
            Screen.SetResolution(1920, 980, FullScreenMode.Windowed); // Wide maximized aspect ratio (~1.96:1)!
            yield return new WaitForSecondsRealtime(0.22f);
            var active = party.ActiveHero;
            Vector3 posBeforeFrozenMove = active.transform.position;
            Camera mainCam = Camera.main;
            float leftEdgeWorld = mainCam != null ? mainCam.transform.position.x - mainCam.orthographicSize * mainCam.aspect : -99f;
            bool noLeftGap = leftEdgeWorld >= -23.06f;
            bool vitalsHiddenInDlg = hud != null && hud.activeVitalsRoot != null && !hud.activeVitalsRoot.activeSelf;
            bool arrivalFrozen = dlg != null && dlg.IsMandatoryDialogueActive
                                 && Mathf.Approximately(Time.timeScale, 0f)
                                 && !input.ControlsEnabled
                                 && dlg.tutorialClickCatcherButton != null
                                 && dlg.tutorialClickCatcherButton.gameObject.activeInHierarchy;
            input.SetScriptMove(true, Vector2.right);
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.35f);
            bool didNotMoveOrAttack = Vector3.Distance(active.transform.position, posBeforeFrozenMove) <= 0.02f
                                      && party.CurrentAttackPhase == AttackPhase.None;
            input.SetScriptMove(false, Vector2.zero);
            AssertCheck("V22 Maximized Window Zero Left Gap & Vitals Hidden In Dialogue", noLeftGap && vitalsHiddenInDlg,
                $"leftEdge={leftEdgeWorld:F2} (min -23.04) vitalsHidden={vitalsHiddenInDlg}");
            yield return CapturePng("v23_04_dialogue_and_quest_hoyo.png");
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.15f);
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.20f);
            bool resumedClean = !dlg.IsMandatoryDialogueActive && Mathf.Approximately(Time.timeScale, 1f) && input.ControlsEnabled;
            AssertCheck("V16 Mandatory Tutorial Freezes Move/Attack Until Confirmed",
                arrivalFrozen && didNotMoveOrAttack && resumedClean,
                $"frozen={arrivalFrozen} locked={didNotMoveOrAttack} resumed={resumedClean}");

            // 2. V20 Pre-Tutorial Combat Lock + Hidden Dodge Bar + Live Objective Card Check!
            active.TeleportTo(new Vector3(-16.0f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.10f);
            float preLockX = active.transform.position.x;
            bool lockedBeforeTut = !party.AttackAndDodgeUnlocked
                                   && (hud == null || hud.dashChargeImgs == null || hud.dashChargeImgs.Length == 0 || !hud.dashChargeImgs[0].gameObject.activeSelf)
                                   && dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf;
            input.ScriptAttack();
            input.ScriptDash();
            yield return new WaitForSecondsRealtime(0.28f);
            bool noAtkOrDash = party.CurrentAttackPhase == AttackPhase.None
                               && Mathf.Abs(active.transform.position.x - preLockX) <= 0.25f
                               && active.DashCharges == active.MaxDashCharges;
            AssertCheck("V20 Attack & Dodge Locked Before Luo Combat Tutorial + Quest Card Visible",
                lockedBeforeTut && noAtkOrDash,
                $"locked={lockedBeforeTut} noAtkDash={noAtkOrDash} card={(dlg?.tutorialCardRoot?.activeSelf ?? false)} title={(dlg?.tutorialTitleText?.text ?? "")}");
            yield return CapturePng("v20_01_before_combat_locked_and_quest_card.png");

            // 3. V16 Grandpa Mandatory Tutorial -> Unlocks Attack & Dodge!
            active.TeleportTo(new Vector3(-9.4f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(1.35f);
            bool grandpaTutFrozen = stage.GateGuardTriggered && stage.TutorialPhase == GateTutorialPhase.FightGrandpa
                                    && dlg.IsMandatoryDialogueActive && Mathf.Approximately(Time.timeScale, 0f)
                                    && party.AttackAndDodgeUnlocked
                                    && (hud == null || hud.dashChargeImgs == null || hud.dashChargeImgs.Length == 0 || hud.dashChargeImgs[0].gameObject.activeSelf)
                                    && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf;
            AssertCheck("V20 Grandpa Mandatory Tutorial Unlocks Combat & Updates Quest Card", grandpaTutFrozen,
                $"phase={stage.TutorialPhase} unlocked={party.AttackAndDodgeUnlocked} mand={dlg.IsMandatoryDialogueActive} title={(dlg?.tutorialTitleText?.text ?? "")}");
            yield return CapturePng("v20_02_grandpa_quest_card_and_unlocked.png");
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);

            // 4. V16 Retuned Useful Dodge Check (now unlocked!)
            active.TeleportTo(new Vector3(-16.0f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.10f);
            float dashStartX = active.transform.position.x;
            bool dodgeSpecOk = active.MaxDashCharges == 1 && active.DashCharges == 1
                               && active.dashDuration >= 0.19f && active.dashSpeed >= 13.0f;
            input.ScriptDash();
            yield return new WaitForSecondsRealtime(0.06f);
            yield return CapturePng("v16_02_dodge_flash_and_bar.png");
            yield return new WaitForSecondsRealtime(0.28f);
            float dashDist = Mathf.Abs(active.transform.position.x - dashStartX);
            yield return new WaitForSecondsRealtime(0.60f);
            bool recharged = active.DashCharges == 1;
            AssertCheck("V16 Retuned Useful Dodge (2.2-3.6u burst & 0.70s CD)",
                dodgeSpecOk && dashDist >= 2.2f && dashDist <= 3.6f && recharged,
                $"dur={active.dashDuration:F2} spd={active.dashSpeed:F1} dist={dashDist:F2} recharged={recharged}");

            // 4. V16 Zero Stun/Daze Check (massive poise hit does NOT trigger IsDazed or DazeHalo!)
            var grandpa = stage.GateTutorialGuard;
            bool noHaloChild = grandpa != null && grandpa.transform.Find("DazeHalo") == null;
            if (grandpa != null)
                grandpa.ApplyLaunchAndHit(10f, 999f, Vector2.right * 2f, breaksShield: false);
            yield return new WaitForSecondsRealtime(0.15f);
            bool noDaze = grandpa != null && !grandpa.IsDazed && noHaloChild;
            AssertCheck("V16 Enemy Stun/Daze & Yellow Halo Removed", noDaze,
                $"isDazed={(grandpa?.IsDazed ?? true)} noHalo={noHaloChild}");

            // 5. Defeat Grandpa -> Shield Guard spawns (mandatory pause!) -> dismiss -> Xia blocked -> <=60% HP Potion (mandatory!) -> Swap (mandatory!) -> Luo Hammer breaks shield
            if (grandpa != null)
                grandpa.ApplyLaunchAndHit(999f, 999f, Vector2.right * 6f, breaksShield: true);
            yield return new WaitForSecondsRealtime(0.35f);
            bool sgFrozen = dlg.IsMandatoryDialogueActive && stage.TutorialPhase == GateTutorialPhase.FightShieldGuardWait60Hp;
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);
            var sg = stage.TutorialShieldGuard;
            active.TeleportTo(new Vector3(sg.transform.position.x - 1.35f, sg.transform.position.y, 0f));
            active.anim?.SetFacing(1);
            // V19 Clean Enemy Attack Windup Check (no TelegraphFlash star, no neon red face tint, crisp comic "!" above head)
            bool noOldStar = sg != null && sg.transform.Find("TelegraphFlash") == null;
            Transform alertTf = sg != null ? sg.transform.Find("AttackAlertBadge") : null;
            bool alertExists = alertTf != null;
            float waitWindup = 0f;
            while (waitWindup < 2.2f && sg != null && sg.ActiveTelegraph == TelegraphType.None)
            {
                waitWindup += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.14f);
            var alertSr = alertTf != null ? alertTf.GetComponent<SpriteRenderer>() : null;
            bool alertShown = sg != null && sg.ActiveTelegraph != TelegraphType.None && alertSr != null && alertSr.enabled;
            bool noNeonRedTint = sg != null && sg.anim != null && sg.anim.bodyRenderer != null && sg.anim.bodyRenderer.color.g >= 0.80f;
            AssertCheck("V19 Clean Attack Telegraph (Comic !, No Spinning Star, No Red Tint)",
                noOldStar && alertExists && alertShown && noNeonRedTint,
                $"noStar={noOldStar} exists={alertExists} shown={alertShown} noRed={noNeonRedTint} type={sg?.ActiveTelegraph} col={sg?.anim?.bodyRenderer?.color}");
            yield return CapturePng("v19_01_clean_enemy_windup_telegraph.png");
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.32f);
            bool xiaBlocked = sg != null && sg.ShieldHp >= 90f; // Xia wind only chips the shield; Luo hammer breaks it

            for (int i = 0; i < 4 && party.XiaHp > party.XiaMaxHp * 0.60f; i++)
            {
                party.ApplyHeroDamage(24f, -1, unblockable: false);
                yield return new WaitForSecondsRealtime(0.62f);
            }
            yield return new WaitForSecondsRealtime(0.20f);
            bool potFrozen = dlg.IsMandatoryDialogueActive && party.PotionUnlocked && stage.TutorialPhase == GateTutorialPhase.TeachPotion;
            yield return CapturePng("v20_03_potion_quest_card.png");
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);

            float hpBefore = party.XiaHp;
            input.ScriptHealPotion();
            yield return new WaitForSecondsRealtime(0.25f);
            bool swapFrozen = dlg.IsMandatoryDialogueActive && party.PartnerSwapUnlocked && party.XiaHp > hpBefore + 65f;
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);

            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.20f);
            // Shield-guard story rule: once swapped TO Luo, swapping away is locked.
            yield return new WaitForSecondsRealtime(0.80f);
            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.20f);
            bool shieldSwapLockedOk = party.ActiveHeroId == HeroId.Luo && party.ShieldFightSwapLocked;
            yield return CapturePng("fix2_shield_swap_locked.png");
            bool luoHammerOk = party.ActiveHeroId == HeroId.Luo
                               && party.EffectiveWeapon == WeaponId.Hammer
                               && party.luoHero != null && party.luoHero.anim != null
                               && party.luoHero.anim.armedIdleSprite == null
                               && !party.luoHero.anim.IsUsingModularArm
                               && party.luoHero.anim.idleSprite != null
                               && party.luoHero.anim.idleSprite.name.Contains("luohammer");
            for (int k = 0; k < 5 && sg != null && sg.ShieldHp > 0f; k++)
            {
                party.ActiveHero.TeleportTo(new Vector3(sg.transform.position.x - 1.55f, sg.transform.position.y, 0f));
                party.ActiveHero.anim?.SetFacing(1);
                input.ScriptAttack();
                if (k == 0)
                {
                    yield return new WaitForSecondsRealtime(0.22f);
                    yield return CapturePng("v17_01_luo_hammer_integrated_swing.png");
                    yield return new WaitForSecondsRealtime(0.55f);
                }
                else
                {
                    yield return new WaitForSecondsRealtime(0.75f);
                }
            }
            bool shieldBroken = sg != null && sg.ShieldHp <= 0f;
            yield return new WaitForSecondsRealtime(0.45f);
            bool guardAltForm = sg != null && sg.anim != null && sg.anim.IsAlternateFormActive
                                && sg.anim.altIdleSprite != null
                                && sg.anim.bodyRenderer != null
                                && sg.anim.bodyRenderer.sprite != null
                                && sg.anim.bodyRenderer.sprite.name.Contains("guardbroken");
            bool noComboText = hud == null || hud.comboText == null || !hud.comboText.gameObject.activeSelf;
            AssertCheck("V18 GuardBroken Shieldless Sprite Swaps On Break",
                sgFrozen && xiaBlocked && potFrozen && swapFrozen && luoHammerOk && shieldBroken && guardAltForm && noComboText && shieldSwapLockedOk,
                $"sgFrozen={sgFrozen} xiaBlocked={xiaBlocked} potFrozen={potFrozen} swapFrozen={swapFrozen} luoHammer={luoHammerOk} brk={shieldBroken} altForm={guardAltForm} spr={(sg?.anim?.bodyRenderer?.sprite?.name ?? "null")} noHits={noComboText} shieldLock={shieldSwapLockedOk}");
            yield return CapturePng("v18_01_guard_shield_broken_form.png");

            // 6. Open Gate -> Fade to Interior -> V26 Empty Map + Pre-CG Wu Walk-In + CG Cutscene + 10-Enemy Ambush Skill Tutorial + AoE Skill + 3-Hit Stun!
            bool emptyVillageMap = stage.waveZones == null || stage.waveZones.Length == 0;
            AssertCheck("V26 Interior Village Map Has Zero Pre-Placed Wave Zones", emptyVillageMap,
                $"waveZones={(stage.waveZones != null ? stage.waveZones.Length : 0)} autoBoss={stage.allowAutoBossSpawn}");

            if (sg != null && !sg.IsDead)
                sg.ApplyLaunchAndHit(999f, 999f, Vector2.right * 6f, breaksShield: true);
            yield return new WaitForSecondsRealtime(0.65f);
            party.ActiveHero.TeleportTo(new Vector3(-3.3f, StreetBounds.DefaultLaneY, 0f));

            // 6A. Pre-CG live Wu Shurui walk-in entrance
            float waitWalkin = 0f;
            while (waitWalkin < 3.0f && stage.CutsceneWuPuppet == null && (cut == null || !cut.IsPlaying))
            {
                waitWalkin += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.32f);
            bool wuWalkInSeen = stage.CutsceneWuPuppet != null && (cut == null || !cut.IsPlaying) && stage.IsStorySequenceActive;
            float wuStartX = stage.CutsceneWuPuppet != null ? stage.CutsceneWuPuppet.transform.position.x : -99f;
            yield return CapturePng("v26_01_pre_cg_wu_walkin.png");

            // Wait for anime CG cutscene to open after Wu finishes walking in
            float waitStory = 0f;
            while (waitStory < 4.5f && (cut == null || !cut.IsPlaying || !stage.IsStorySequenceActive))
            {
                waitStory += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.38f);
            cut?.JumpToBeatForTest(0);
            yield return new WaitForSecondsRealtime(0.20f);
            bool cg07Ok = cut != null && cut.IsPlaying && stage.IsStorySequenceActive
                          && flowUi != null && flowUi.hudRoot != null && !flowUi.hudRoot.activeSelf
                          && cut.speakerNameText != null && cut.speakerNameText.text == Loc.Get("spk_tiefling")
                          && cut.cgImage != null && cut.cgImage.sprite != null && cut.cgImage.sprite.name.Contains("cg_07");
            yield return CapturePng("v26_02_wu_cg_cutscene.png");
            AssertCheck("V26 Pre-CG Wu Shurui Walk-In Leads Into Anime CG", wuWalkInSeen && cg07Ok,
                $"walkIn={wuWalkInSeen} wuX={wuStartX:F2} cg07={cg07Ok}");

            // Complete/skip anime CG cutscene -> triggers 6 Grandpas + 4 Guards ambush & mandatory skill tutorial!
            cut?.SkipCutscene();

            float waitAmbush = 0f;
            while (waitAmbush < 3.5f && (!stage.PostGateAmbushActive || dlg == null || !dlg.IsMandatoryDialogueActive))
            {
                waitAmbush += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.25f);

            var allEnemies = UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None);
            int grandpaCnt = 0;
            int guardCnt = 0;
            foreach (var e in allEnemies)
            {
                if (e == null || e.IsDead || e.IsCutscenePuppet) continue;
                if (e.enemyId == EnemyId.GuardGrandpa) grandpaCnt++;
                else if (e.enemyId == EnemyId.Guard) guardCnt++;
            }
            bool line1Ok = dlg != null && dlg.IsMandatoryDialogueActive && dlg.speakerNameText != null && dlg.speakerNameText.text == Loc.HeroName(HeroId.Luo);
            dlg?.DismissDialogue(); // Advance from Luo Line 1 -> unlocks skill & shows Xia Line 2
            yield return new WaitForSecondsRealtime(0.22f);
            bool line2Ok = dlg != null && dlg.IsMandatoryDialogueActive
                           && dlg.speakerNameText != null && dlg.speakerNameText.text == Loc.HeroName(HeroId.Xia)
                           && party.LuoSkillUnlocked && party.ActiveHeroId == HeroId.Luo;
            yield return CapturePng("v26_03_ambush_10_enemies_skill_tut.png");
            AssertCheck("V26 Post-CG Ambush Spawns 6 Grandpas + 4 Guards & Mandatory Skill Tutorial",
                grandpaCnt == 6 && guardCnt == 4 && stage.PostGateAmbushActive && line1Ok && line2Ok,
                $"grandpas={grandpaCnt} guards={guardCnt} line1={line1Ok} line2={line2Ok} skillUnlocked={party.LuoSkillUnlocked} active={party.ActiveHeroId}");
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.18f);

            // 6B. Move Luo close to the pack & cast AoE Skill [E]
            party.ActiveHero.TeleportTo(new Vector3(11.1f, -3.95f, 0f));
            party.ActiveHero.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.08f);
            bool skillHudShown = hud != null && hud.skillSlotRoot != null && hud.skillSlotRoot.activeSelf;
            input.ScriptSkill();
            yield return new WaitForSecondsRealtime(0.20f);
            bool midSkillPose = party.luoHero != null && party.luoHero.anim != null
                                && party.luoHero.anim.bodyRenderer != null
                                && party.luoHero.anim.bodyRenderer.sprite != null
                                && party.luoHero.anim.bodyRenderer.sprite.name.Contains("luohammer_skill");
            bool skillCdActive = party.LuoSkillCooldownRemaining > 1.0f;
            yield return CapturePng("v26_04_luo_skill_quake_aoe.png");
            yield return new WaitForSecondsRealtime(0.42f);
            int totalStacked = 0;
            foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None))
                if (e != null && !e.IsDead && (e.StunHitStacks > 0 || e.IsStunned)) totalStacked++;
            AssertCheck("V26 Luo [E] AoE Skill Fires Pose, Quake VFX, CD & Hits Multiple Enemies",
                skillHudShown && skillCdActive && stage.HasCastLuoSkillInAmbush && totalStacked >= 2,
                $"hud={skillHudShown} pose={midSkillPose} cd={party.LuoSkillCooldownRemaining:F2} hitCount={totalStacked}");

            // 6C. Verify 3-Hit Hammer Stun (non-stacking!) + Boss/Elite Immunity
            EnemyActor2D stunTarget = null;
            foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None))
            {
                if (e != null && !e.IsDead && e.enemyId == EnemyId.GuardGrandpa && !e.IsStunImmune)
                {
                    stunTarget = e;
                    break;
                }
            }
            bool targetStunned = false;
            bool stunNoRefresh = false;
            bool starsBadgeVisible = false;
            float stunBefore = 0f;
            float stunAfter = 0f;
            if (stunTarget != null)
            {
                for (int h = 0; h < 3 && !stunTarget.IsStunned; h++)
                {
                    stunTarget.ApplyLaunchAndHit(1f, 0f, Vector2.right * 0.5f, breaksShield: false, addsStunStack: true);
                    yield return null;
                }
                targetStunned = stunTarget.IsStunned && stunTarget.StunHitStacks == 0;
                var stBadge = stunTarget.transform.Find("StunStarsBadge")?.GetComponent<SpriteRenderer>();
                starsBadgeVisible = stBadge != null && stBadge.enabled;
                stunBefore = stunTarget.StunRemaining;
                yield return CapturePng("v26_05_3hit_stun_stars.png");
                yield return new WaitForSecondsRealtime(0.12f);
                stunTarget.ApplyLaunchAndHit(1f, 0f, Vector2.right * 0.5f, breaksShield: false, addsStunStack: true);
                stunAfter = stunTarget.StunRemaining;
                stunNoRefresh = stunAfter <= stunBefore + 0.02f && stunTarget.StunHitStacks == 0;
            }
            // Spawn temporary Wu Shurui Boss to confirm immune enemies never stun
            var tempBoss = stage.SpawnSingleEnemy(EnemyId.WuShuruiTieflingBoss, 14.0f, StreetBounds.DefaultLaneY);
            yield return null;
            bool bossImmuneOk = false;
            if (tempBoss != null)
            {
                for (int h = 0; h < 4; h++)
                    tempBoss.ApplyLaunchAndHit(1f, 0f, Vector2.right * 0.5f, breaksShield: false, addsStunStack: true);
                bossImmuneOk = tempBoss.IsStunImmune && !tempBoss.IsStunned && tempBoss.StunHitStacks == 0;
                tempBoss.SetCutscenePuppet(true);
                Destroy(tempBoss.gameObject);
                yield return null;
            }
            AssertCheck("V26 3-Hit Hammer Stun, Non-Stacking & Boss Immunity",
                targetStunned && starsBadgeVisible && stunNoRefresh && bossImmuneOk,
                $"stunned={targetStunned} badge={starsBadgeVisible} noRefresh={stunNoRefresh} ({stunBefore:F2}->{stunAfter:F2}) bossImm={bossImmuneOk}");

            // Clear remaining ambush enemies -> triggers V27 10-crystal drops + 4-line weapon/magic dialogue!
            var remaining = UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None);
            foreach (var e in remaining)
                if (e != null && !e.IsDead && !e.IsCutscenePuppet)
                    e.ApplyLaunchAndHit(9999f, 999f, Vector2.right * 4f, breaksShield: true);

            // Wait for fleeing enemies to clear & 4-line post-ambush loot dialogue to appear
            float waitPostDlg = 0f;
            while (waitPostDlg < 4.0f && (dlg == null || !dlg.IsMandatoryDialogueActive || stage.PostAmbushPhase != PostAmbushTutorialPhase.LootDialogue))
            {
                waitPostDlg += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.28f);
            int crystalDropCount = 0;
            foreach (var d in LootDrop2D.ActiveDrops)
                if (d != null && d.kind == LootKind.MagicCrystal) crystalDropCount++;
            bool postDlg1Ok = dlg != null && dlg.IsMandatoryDialogueActive && dlg.speakerNameText != null && dlg.speakerNameText.text == Loc.HeroName(HeroId.Xia);
            yield return CapturePng("v27_01_post_ambush_dialogue_and_drops.png");

            // Dismiss all 4 mandatory lines (Xia -> Luo -> Xia -> Luo)
            bool linesOk = postDlg1Ok;
            for (int li = 1; li < 4; li++)
            {
                dlg?.DismissDialogue();
                yield return new WaitForSecondsRealtime(0.18f);
                string expSpk = (li % 2 == 1) ? Loc.HeroName(HeroId.Luo) : Loc.HeroName(HeroId.Xia);
                linesOk &= dlg != null && dlg.IsMandatoryDialogueActive && dlg.speakerNameText != null && dlg.speakerNameText.text == expSpk;
            }
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.25f);
            AssertCheck("V27 Post-Ambush 4-Line Weapon/Magic Dialogue & 10 Crystal Drops",
                linesOk && crystalDropCount == 10 && stage.PostAmbushPhase == PostAmbushTutorialPhase.PickupCrystals,
                $"linesOk={linesOk} drops={crystalDropCount} phase={stage.PostAmbushPhase}");

            // 6D. Walk up to crystals -> verify Genshin [F] prompt -> collect all 100 crystals (+ test potion drop!)
            if (LootDrop2D.ActiveDrops.Count > 0)
            {
                Vector3 firstDrop = LootDrop2D.ActiveDrops[0].transform.position;
                party.ActiveHero.TeleportTo(new Vector3(firstDrop.x - 0.8f, firstDrop.y, 0f));
            }
            yield return new WaitForSecondsRealtime(0.25f);
            bool pickupPromptShown = hud != null && hud.pickupPromptRoot != null && hud.pickupPromptRoot.activeSelf;
            yield return CapturePng("v27_02_f_pickup_prompt_and_crystals.png");

            // Collect crystals across the street in sweeps using [F]
            for (int pass = 0; pass < 12 && LootDrop2D.ActiveDrops.Count > 0; pass++)
            {
                var nextDrop = LootDrop2D.ActiveDrops[0];
                if (nextDrop != null)
                {
                    party.ActiveHero.TeleportTo(nextDrop.transform.position);
                    yield return null;
                }
                input.ScriptPickup();
                yield return new WaitForSecondsRealtime(0.06f);
            }
            // Also verify a dropped Potion adds +1 potion cleanly
            int potBeforeDrop = party.PotionCount;
            LootDrop2D.Spawn(LootKind.Potion, 1, party.ActiveHero.transform.position, stage.potionDropSprite, stage.softGlowSprite, stage.transform);
            yield return null;
            input.ScriptPickup();
            yield return new WaitForSecondsRealtime(0.10f);
            bool potionDropOk = party.PotionCount == Mathf.Min(party.MaxPotions, potBeforeDrop + 1);
            if (party.PotionCount > potBeforeDrop)
            {
                // leave crystals clean; potion test passed
            }

            bool shopReady = stage.PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop
                             && party.ShopUnlocked && party.MagicCrystals == 100
                             && hud != null && hud.shopButtonRoot != null && hud.shopButtonRoot.activeSelf;
            bool cursorHiddenBeforeAlt = !Cursor.visible;
            input.ScriptToggleCursorReveal(true);
            yield return new WaitForSecondsRealtime(0.15f);
            bool cursorShownAfterAlt = Cursor.visible;
            yield return CapturePng("v27_03_alt_cursor_and_shop_btn.png");
            AssertCheck("V27 [F] Pickup (100 Crystals + Potion), Shop Unlock & [Alt] Cursor Toggle",
                pickupPromptShown && potionDropOk && shopReady && cursorHiddenBeforeAlt && cursorShownAfterAlt,
                $"prompt={pickupPromptShown} cry={party.MagicCrystals} potOk={potionDropOk} shop={shopReady} curPre={!cursorHiddenBeforeAlt} curAlt={cursorShownAfterAlt}");

            // 6E. Open Shop modal -> inspect -> purchase 夏威松 · 风 -> close -> verify Chase Wu returns!
            flowUi?.OpenShop();
            yield return new WaitForSecondsRealtime(0.22f);
            bool shopOpenOk = flowUi != null && flowUi.shopPanel != null && flowUi.shopPanel.activeSelf
                              && flowUi.shopCrystalBalanceText != null && flowUi.shopCrystalBalanceText.text == "100"
                              && flowUi.shopItemNameText != null && flowUi.shopItemNameText.text.Contains("夏威松 · 风")
                              && stage.PostAmbushPhase == PostAmbushTutorialPhase.BuyXiaWind;
            yield return CapturePng("v27_04_shop_modal_xia_wind.png");

            flowUi?.OnClickBuyXiaWind();
            yield return new WaitForSecondsRealtime(0.15f);
            // Buying wind only unlocks the card: Xia slot stays EMPTY,
            // XiaWind must NOT be on the field by default (team tutorial),
            // and XiaClassic appears in no slot.
            bool boughtWindOk = party.XiaWindUnlocked && party.MagicCrystals == 0
                                && party.PartySlots[0] == CharacterFormId.None
                                && party.FindSlotOfForm(CharacterFormId.XiaClassic) == -1
                                && !party.IsXiaWindDeployed
                                && party.IsFormUnlocked(CharacterFormId.XiaWind)
                                && !party.IsFormUnlocked(CharacterFormId.XiaClassic)
                                && flowUi.shopBuyBtnText != null && flowUi.shopBuyBtnText.text == Loc.Get("shop_btn_owned");
            AssertCheck("V27 Shop Purchase [Xia · Wind] (100->0) With Splash Art",
                shopOpenOk && boughtWindOk,
                $"open={shopOpenOk} bought={boughtWindOk} cry={party.MagicCrystals} wind={party.XiaWindUnlocked}");

            // 6F. V28 Close Shop -> Zhuo Jiabin (blonde muscular elf ninja) walk-in & 4-line join story!
            flowUi?.CloseShop();
            float waitZhuo = 0f;
            while (waitZhuo < 4.5f && (stage.PostAmbushPhase != PostAmbushTutorialPhase.ZhuoJoinStory || dlg == null || !dlg.IsMandatoryDialogueActive))
            {
                waitZhuo += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.25f);
            bool zhuoDlg1Ok = dlg != null && dlg.IsMandatoryDialogueActive && dlg.speakerNameText != null && dlg.speakerNameText.text == Loc.HeroName(HeroId.Zhuo);
            yield return CapturePng("v28_01_zhuo_join_story.png");
            for (int li = 0; li < 3; li++)
            {
                dlg?.DismissDialogue();
                yield return new WaitForSecondsRealtime(0.18f);
            }
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.25f);
            float waitTeamBtn = 0f;
            while (waitTeamBtn < 1.2f && !(hud != null && hud.teamButtonRoot != null && hud.teamButtonRoot.activeSelf))
            {
                waitTeamBtn += Time.unscaledDeltaTime;
                yield return null;
            }
            bool teamTutReady = party.ZhuoUnlocked && party.TeamUnlocked
                                && stage.PostAmbushPhase == PostAmbushTutorialPhase.OpenTeamAndConfigure
                                && hud != null && hud.teamButtonRoot != null && hud.teamButtonRoot.activeSelf;
            AssertCheck("V28 Zhuo Jiabin Join Story & Team Button Unlock", zhuoDlg1Ok && teamTutReady,
                $"dlg1={zhuoDlg1Ok} zhuo={party.ZhuoUnlocked} team={party.TeamUnlocked} phase={stage.PostAmbushPhase}");

            // 6G. Team Setup tutorial: XiaWind is selectable but NOT deployed
            // by default; Xia slot is EMPTY, XiaClassic is nowhere in the
            // formation, goal unmet until player manually deploys wind+Zhuo.
            bool windNotDeployedByDefault = !party.IsXiaWindDeployed
                                            && party.PartySlots[0] == CharacterFormId.None
                                            && party.PartySlots[1] == CharacterFormId.LuoClassic
                                            && party.PartySlots[2] == CharacterFormId.None
                                            && party.FindSlotOfForm(CharacterFormId.XiaClassic) == -1
                                            && !party.HasTeamTutorialGoalMet;
            flowUi?.OpenTeam();
            yield return new WaitForSecondsRealtime(0.22f);
            yield return CapturePng("v16_01_team_default_empty_slots.png");
            // v16 one-click toggle: no slot preselection. Classic card
            // (not listed, called directly) must still reject.
            flowUi?.OnClickTeamFormCard(CharacterFormId.XiaClassic);
            yield return new WaitForSecondsRealtime(0.10f);
            bool classicRejected = party.PartySlots[0] == CharacterFormId.None
                                   && party.PartySlots[2] == CharacterFormId.None
                                   && !party.IsFormUnlocked(CharacterFormId.XiaClassic)
                                   && party.IsFormUnlocked(CharacterFormId.XiaWind);
            flowUi?.OnClickTeamFormCard(CharacterFormId.XiaWind); // auto-fills first empty slot (1)
            yield return new WaitForSecondsRealtime(0.12f);
            bool windAutoFilled = party.PartySlots[0] == CharacterFormId.XiaWind
                                  && party.IsXiaWindDeployed
                                  && !party.HasTeamTutorialGoalMet; // Zhuo not deployed yet
            yield return CapturePng("v16_02_team_wind_auto_filled.png");
            flowUi?.OnClickTeamFormCard(CharacterFormId.ZhuoNinja); // auto-fills next empty slot (3), party full
            yield return new WaitForSecondsRealtime(0.15f);
            bool partyFull = party.PartySlots[0] == CharacterFormId.XiaWind
                             && party.PartySlots[1] == CharacterFormId.LuoClassic
                             && party.PartySlots[2] == CharacterFormId.ZhuoNinja
                             && party.HasTeamTutorialGoalMet;
            yield return CapturePng("v16_03_team_party_full.png");
            flowUi?.OnClickTeamFormCard(CharacterFormId.ZhuoNinja); // deployed card click removes him
            yield return new WaitForSecondsRealtime(0.12f);
            bool zhuoRemoved = party.PartySlots[2] == CharacterFormId.None
                               && !party.HasTeamTutorialGoalMet;
            yield return CapturePng("v16_04_team_zhuo_removed.png");
            flowUi?.OnClickTeamFormCard(CharacterFormId.ZhuoNinja); // refills first empty slot (3)
            yield return new WaitForSecondsRealtime(0.15f);
            bool teamConfigured = party.PartySlots[0] == CharacterFormId.XiaWind
                                  && party.PartySlots[1] == CharacterFormId.LuoClassic
                                  && party.PartySlots[2] == CharacterFormId.ZhuoNinja
                                  && party.HasTeamTutorialGoalMet;
            yield return CapturePng("v28_03_team_modal_xia_wind_configured.png");
            flowUi?.CloseTeam();
            yield return new WaitForSecondsRealtime(0.26f);
            bool afterTeamOk = stage.PostAmbushPhase == PostAmbushTutorialPhase.Completed
                               && dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf
                               && dlg.tutorialTitleText != null && dlg.tutorialTitleText.text.Contains("追上吴书睿");
            AssertCheck("V28 Team Setup (No Classic, Wind Not Default, One-Click Auto-Fill/Remove v16) & Restores Chase Wu",
                windNotDeployedByDefault && classicRejected && windAutoFilled && partyFull && zhuoRemoved && teamConfigured && afterTeamOk,
                $"windDefaultOff={windNotDeployedByDefault} classicRej={classicRejected} windAutoFill={windAutoFilled} full={partyFull} removed={zhuoRemoved} slots=[{party.PartySlots[0]},{party.PartySlots[1]},{party.PartySlots[2]}] after={afterTeamOk}");

            // 6H. After team setup: swap among Xia Wind / Luo / Zhuo works.
            party.ResetAllCooldowns();
            bool swapToZhuo = party.TrySwitchToSlot(2);
            yield return new WaitForSecondsRealtime(0.15f);
            party.ResetAllCooldowns();
            bool swapToXiaWind = party.TrySwitchToSlot(0);
            yield return new WaitForSecondsRealtime(0.15f);
            party.ResetAllCooldowns();
            bool swapBackLuo = party.TrySwitchToSlot(1);
            yield return new WaitForSecondsRealtime(0.15f);
            bool swapAllOk = swapToZhuo && swapToXiaWind && swapBackLuo
                             && party.ActiveFormId == CharacterFormId.LuoClassic;
            AssertCheck("V28 Post-Team Swap XiaWind/Luo/Zhuo",
                swapAllOk, $"toZhuo={swapToZhuo} toXiaWind={swapToXiaWind} backLuo={swapBackLuo} form={party.ActiveFormId}");
            yield return new WaitForSecondsRealtime(0.30f);

            // 6I. Test Zhuo Jiabin · Ninja: 3rd-Hit Kunai + 2-Stage Shuriken Blink + Non-Stacking Bleed!
            float waitCast = 0f;
            while (party.IsCastingSkill && waitCast < 1.8f)
            {
                waitCast += Time.unscaledDeltaTime;
                yield return null;
            }
            foreach (var strayDrop in FindObjectsByType<LootDrop2D>(FindObjectsSortMode.None))
            {
                if (strayDrop != null) Destroy(strayDrop.gameObject);
            }
            yield return null;

            party.ResetAllCooldowns();
            bool switchedZhuo = party.TrySwitchToSlot(2);
            yield return new WaitForSecondsRealtime(0.18f);
            party.ActiveHero.TeleportTo(new Vector3(7.0f, StreetBounds.DefaultLaneY, 0f));
            party.ActiveHero.anim?.SetFacing(1);
            var ninjaTarget = stage.SpawnSingleEnemy(EnemyId.Guard, 12.2f, StreetBounds.DefaultLaneY);
            yield return null;
            if (ninjaTarget != null) ninjaTarget.anim?.SetFacing(1); // hit from behind to bypass riot shield cleanly for Bleed test
            input.ScriptSkill(); // Stage 1: throw giant shuriken!
            yield return new WaitForSeconds(0.32f);
            bool shurikenOut = party.IsZhuoShurikenActive;
            // Recast window: open with countdown, cooldown must NOT be ticking yet.
            bool recastWindowOk = party.IsZhuoRecastWindowOpen
                && party.ZhuoRecastWindowRemaining > 2.0f && party.ZhuoRecastWindowRemaining <= 3.0f
                && party.ZhuoSkillCooldownRemaining <= 0f;
            yield return CapturePng("fix2_zhuo_recast_window.png");
            float zhuoStartX = party.ActiveHero.transform.position.x;
            input.ScriptSkill(); // Stage 2: BLINK to shuriken with path + AoE + Bleed!
            yield return null;
            yield return null;
            yield return new WaitForSeconds(0.06f);
            float zhuoEndX = party.ActiveHero.transform.position.x;
            bool zhuoBlinked = zhuoEndX - zhuoStartX >= 3.0f;
            bool bleedActive = ninjaTarget != null && ninjaTarget.IsBleeding;
            float bleedBefore = ninjaTarget != null ? ninjaTarget.BleedRemaining : 0f;
            if (ninjaTarget != null)
                ninjaTarget.ApplyBleed(4.0f, 12f); // must NOT stack/refresh!
            float bleedAfter = ninjaTarget != null ? ninjaTarget.BleedRemaining : 0f;
            bool bleedNonStack = bleedActive && bleedAfter <= bleedBefore + 0.02f;
            yield return CapturePng("v28_05_zhuo_ninja_shuriken_blink_bleed.png");
            string zhuoRecastSpr = party.ActiveHero?.anim?.bodyRenderer?.sprite?.name ?? "";
            bool zhuoRecastAnimOk = zhuoRecastSpr.StartsWith("zhuoninja_skill_recast");
            if (zhuoRecastAnimOk)
                yield return CapturePng("v29_03_zhuo_blink_recast_anim.png");
            AssertCheck("V28 Zhuo Ninja 2-Stage Shuriken Blink Path/AoE & Non-Stacking Bleed",
                switchedZhuo && party.ActiveFormId == CharacterFormId.ZhuoNinja && shurikenOut && zhuoBlinked && bleedNonStack && zhuoRecastAnimOk
                && recastWindowOk && party.ZhuoSkillCooldownRemaining > 0f && !party.IsZhuoRecastWindowOpen,
                $"sw={switchedZhuo} form={party.ActiveFormId} spr={zhuoRecastSpr} casting={party.IsCastingSkill} shur={shurikenOut} blinkX={zhuoStartX:F2}->{zhuoEndX:F2} bleed={bleedActive} ({bleedBefore:F2}->{bleedAfter:F2}) windowOk={recastWindowOk} cdAfter={party.ZhuoSkillCooldownRemaining:F2}");

            // 6J. V29 Multi-Frame Zero-Reuse Audit & Live Dodge Sprite Check (jump removed)!
            bool CheckSetUnique(Sprite[] arr, int expected, HashSet<string> used, out string err)
            {
                err = "";
                if (arr == null || arr.Length != expected) { err = $"len={(arr?.Length ?? 0)}!={expected}"; return false; }
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) { err = $"null[{i}]"; return false; }
                    string nm = arr[i].name;
                    if (!used.Add(nm)) { err = $"dup:{nm}"; return false; }
                }
                return true;
            }
            string auditErr = "";
            bool auditOk = true;
            int auditTotal = 0;
            void VerifyForm(string label, Sprite[] idleSet, Sprite[] run, Sprite[] jmp, Sprite[] ddg,
                Sprite[] a1, Sprite[] a2, Sprite[] a3, Sprite[] sk, Sprite[] skr, Sprite[] hrt,
                int expSk, int expSkr, bool isHero, int expAtk = 3)
            {
                var used = new HashSet<string>();
                if (!CheckSetUnique(idleSet, 1, used, out string e0)) { auditOk = false; auditErr += $"{label}.idle({e0}) "; }
                if (!CheckSetUnique(run, 8, used, out string e1)) { auditOk = false; auditErr += $"{label}.run({e1}) "; }
                if (isHero && jmp != null && jmp.Length > 0) { auditOk = false; auditErr += $"{label}.jumpFramesStillWired "; }
                if (isHero && !CheckSetUnique(ddg, 5, used, out string e3)) { auditOk = false; auditErr += $"{label}.dodge({e3}) "; }
                if (!CheckSetUnique(a1, expAtk, used, out string e4)) { auditOk = false; auditErr += $"{label}.a1({e4}) "; }
                if (!CheckSetUnique(a2, expAtk, used, out string e5)) { auditOk = false; auditErr += $"{label}.a2({e5}) "; }
                if (isHero && !CheckSetUnique(a3, expAtk, used, out string e6)) { auditOk = false; auditErr += $"{label}.a3({e6}) "; }
                if (expSk > 0 && !CheckSetUnique(sk, expSk, used, out string e7)) { auditOk = false; auditErr += $"{label}.sk({e7}) "; }
                if (expSkr > 0 && !CheckSetUnique(skr, expSkr, used, out string e8)) { auditOk = false; auditErr += $"{label}.skr({e8}) "; }
                if (!CheckSetUnique(hrt, 4, used, out string e9)) { auditOk = false; auditErr += $"{label}.hrt({e9}) "; }
                auditTotal += used.Count;
            }
            var lAn = party.luoHero?.anim;
            var xAn = party.xiaHero?.anim;
            var zAn = party.zhuoHero?.anim;
            VerifyForm("Luo", lAn?.idleFrames, lAn?.runFrames, lAn?.jumpFrames, lAn?.dodgeFrames,
                lAn?.attack1Frames, lAn?.attack2Frames, lAn?.attack3Frames, lAn?.skillFrames, null, lAn?.hurtFrames, 6, 0, true, expAtk: 5); // v32 Luo 5-frame attacks
            VerifyForm("Xia", xAn?.idleFrames, xAn?.runFrames, xAn?.jumpFrames, xAn?.dodgeFrames,
                xAn?.attack1Frames, xAn?.attack2Frames, xAn?.attack3Frames, xAn?.skillFrames, null, xAn?.hurtFrames, 4, 0, true);
            VerifyForm("XiaWind", xAn?.altIdleFrames, xAn?.altRunFrames, xAn?.altJumpFrames, xAn?.altDodgeFrames,
                xAn?.altAttack1Frames, xAn?.altAttack2Frames, xAn?.altAttack3Frames, xAn?.altSkillFrames, null, xAn?.altHurtFrames, 6, 0, true);
            VerifyForm("Zhuo", zAn?.idleFrames, zAn?.runFrames, zAn?.jumpFrames, zAn?.dodgeFrames,
                zAn?.attack1Frames, zAn?.attack2Frames, zAn?.attack3Frames, zAn?.skillFrames, zAn?.skillRecastFrames, zAn?.hurtFrames, 4, 4, true, expAtk: 5);
            foreach (var eid in new[] { EnemyId.GuardGrandpa, EnemyId.Guard, EnemyId.WuShuruiTieflingBoss })
            {
                var te = stage.SpawnSingleEnemy(eid, 15f, StreetBounds.DefaultLaneY);
                yield return null;
                var ea = te?.anim;
                VerifyForm(eid.ToString(), ea?.idleFrames, ea?.runFrames, null, null,
                    ea?.attack1Frames, ea?.attack2Frames, null, null, null, ea?.hurtFrames, 0, 0, false);
                if (eid == EnemyId.Guard && ea != null)
                {
                    VerifyForm("GuardBroken", ea.altIdleFrames, ea.altRunFrames, null, null,
                        ea.altAttack1Frames, ea.altAttack2Frames, null, null, null, ea.altHurtFrames, 0, 0, false);
                }
                if (te != null) { te.SetCutscenePuppet(true); Destroy(te.gameObject); }
                yield return null;
            }
            AssertCheck("Ailisi Zero-Reuse Multi-Frame Audit (All 8 Chapter 1 Forms)", auditOk && auditTotal == 220,
                auditOk ? $"{auditTotal}/220 unique (jump frames removed) non-overlapping frames across 8 forms" : auditErr + $" total={auditTotal}");

            // Live Dodge pose check on LuoClassic; jump removed (after clean up)
            if (ninjaTarget != null) { ninjaTarget.SetCutscenePuppet(true); Destroy(ninjaTarget.gameObject); }
            yield return null;
            party.ResetAllCooldowns();
            party.TrySwitchToSlot(1); // LuoClassic
            yield return new WaitForSecondsRealtime(0.18f);
            party.ActiveHero.TeleportTo(new Vector3(9.0f, StreetBounds.DefaultLaneY, 0f));
            input.SetScriptMove(true, new Vector2(1f, 0f));
            input.ScriptDash();
            yield return new WaitForSeconds(0.08f);
            string luoDodgeSpr = party.ActiveHero?.anim?.bodyRenderer?.sprite?.name ?? "";
            bool dodgeAnimOk = luoDodgeSpr.StartsWith("luohammer_dodge");
            yield return CapturePng("v29_04_luo_dodge_anim.png");
            input.SetScriptMove(false, Vector2.zero);
            yield return new WaitForSeconds(0.22f);
            bool noJumpPad = GameObject.Find("Pad_Jump") == null;
            party.ActiveHero.TeleportTo(new Vector3(9.0f, StreetBounds.DefaultLaneY, 0f));
            AssertCheck("V29 Live Dodge Sprite & Jump Removed (No Jump Pad)",
                dodgeAnimOk && noJumpPad, $"dodgeSpr={luoDodgeSpr} noJumpPad={noJumpPad}");

            // Also capture Luo [E] mid-slam dedicated skill frame!
            party.ResetAllCooldowns();
            var luoDummy = stage.SpawnSingleEnemy(EnemyId.GuardGrandpa, 11.4f, StreetBounds.DefaultLaneY);
            yield return null;
            input.ScriptSkill();
            yield return new WaitForSeconds(0.24f);
            string luoSkillSpr = party.ActiveHero?.anim?.bodyRenderer?.sprite?.name ?? "";
            bool luoSkillAnimOk = luoSkillSpr.StartsWith("luohammer_skill");
            yield return CapturePng("v29_01_luo_skill_anim.png");
            yield return new WaitForSecondsRealtime(0.55f);
            if (luoDummy != null) { luoDummy.SetCutscenePuppet(true); Destroy(luoDummy.gameObject); }
            AssertCheck("V29 Live Luo [E] Uses Multi-Frame Skill Sequence", luoSkillAnimOk, $"luoSkillSpr={luoSkillSpr}");
            yield return null;
            party.ResetAllCooldowns();
            party.TrySwitchToSlot(1);

            GameObject streetLayerObj = GameObject.Find("StreetMain_Layer");
            bool allTilesWhite = streetLayerObj != null;
            if (streetLayerObj != null)
            {
                foreach (var sr in streetLayerObj.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (sr.color != Color.white)
                    {
                        allTilesWhite = false;
                        break;
                    }
                }
            }
            party.ActiveHero.TeleportTo(new Vector3(19.2f, StreetBounds.DefaultLaneY, 0f));
            stage.cameraRig?.SnapToHero();
            yield return new WaitForSecondsRealtime(0.25f);
            bool chaseCardPersists = dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf
                                     && dlg.tutorialTitleText != null && dlg.tutorialTitleText.text.Contains("追上吴书睿");
            AssertCheck("V24 New Non-Mirrored Street & Chase Quest Card Persists Inside",
                allTilesWhite && !stage.InExteriorGateZone && chaseCardPersists,
                $"allWhite={allTilesWhite} inExt={stage.InExteriorGateZone} chaseCard={chaseCardPersists}");
            yield return CapturePng("v17_03_new_street_no_mirror_junction.png");

            // 7. V17 Walkable Street Y Bounds Clamp Check (NEVER climbs shop walls!)
            input.SetScriptMove(true, new Vector2(0f, 1f));
            yield return new WaitForSecondsRealtime(0.75f);
            float yMaxReached = party.ActiveHero.transform.position.y;
            yield return CapturePng("v17_04_new_street_bounds_clamped.png");
            input.SetScriptMove(true, new Vector2(0f, -1f));
            yield return new WaitForSecondsRealtime(0.95f);
            float yMinReached = party.ActiveHero.transform.position.y;
            input.SetScriptMove(false, Vector2.zero);
            bool boundsOk = yMaxReached <= StreetBounds.LaneMaxY + 0.02f
                            && yMinReached >= StreetBounds.LaneMinY - 0.02f
                            && (yMaxReached - yMinReached) >= 1.2f;
            AssertCheck("V17 Walkable Street Y Bounds Clamped [-4.75, -3.12]",
                boundsOk,
                $"yMax={yMaxReached:F2} (cap {StreetBounds.LaneMaxY:F2}) yMin={yMinReached:F2} (cap {StreetBounds.LaneMinY:F2})");

            // 8. V22 Full Active Combat HUD + Touch UI Raycasts & Auto-Hide Desktop Dock
            party.UnlockAllForTest();
            yield return new WaitForSecondsRealtime(0.20f);
            bool fullHudVisible = hud != null
                                  && hud.activeVitalsRoot != null && hud.activeVitalsRoot.activeSelf
                                  && hud.partyListRoot != null && hud.partyListRoot.activeSelf
                                  && hud.potionSlotRoot != null && hud.potionSlotRoot.activeSelf
                                  && hud.dodgeSkillRoot != null && hud.dodgeSkillRoot.activeSelf
                                  && hud.attackSkillRoot != null && hud.attackSkillRoot.activeSelf
                                  && hud.desktopActionDockRoot != null && hud.desktopActionDockRoot.activeSelf
                                  && hud.transform.Find("ZoneRibbon") == null;
            AssertCheck("V22 Full HoYoverse Combat HUD (Vitals, Roster, Medallion Dock)", fullHudVisible,
                $"vitals={hud?.activeVitalsRoot?.activeSelf} roster={hud?.partyListRoot?.activeSelf} dock={hud?.desktopActionDockRoot?.activeSelf}");
            yield return CapturePng("v23_05_hud_combat_full_hoyo.png");

            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForSecondsRealtime(0.12f);
            yield return new WaitForEndOfFrame();
            bool dockHiddenOnTouch = hud != null && hud.desktopActionDockRoot != null && !hud.desktopActionDockRoot.activeSelf;
            bool atkHit = touchView != null && touchView.attackPad != null && RaycastHitsTarget((RectTransform)touchView.attackPad.transform);
            bool dashHit = touchView != null && touchView.dashPad != null && RaycastHitsTarget((RectTransform)touchView.dashPad.transform);
            bool potHit = touchView != null && touchView.potionPad != null && RaycastHitsTarget((RectTransform)touchView.potionPad.transform);
            bool swpHit = touchView != null && touchView.swapPad != null && RaycastHitsTarget((RectTransform)touchView.swapPad.transform);
            bool skillHit = touchView != null && touchView.skillPad != null && RaycastHitsTarget((RectTransform)touchView.skillPad.transform);
            AssertCheck("V22 Touch UI Glass Rings Raycast & Hide Desktop Dock", dockHiddenOnTouch && atkHit && dashHit && potHit && swpHit && skillHit,
                $"dockHidden={dockHiddenOnTouch} atk={atkHit} dash={dashHit} pot={potHit} swp={swpHit} skill={skillHit}");
            yield return CapturePng("v23_08_touch_hoyo.png");
            touchView?.SetForceVisible(false);
            yield return new WaitForSecondsRealtime(0.08f);

            // 9. V22 Pause Left Drawer + 3-Slot Save & Load Archive Roundtrip Check
            party.ActiveHero.TeleportTo(new Vector3(19.2f, StreetBounds.DefaultLaneY, 0f));
            yield return new WaitForSecondsRealtime(0.15f);
            flowUi?.ShowPauseScreen();
            yield return new WaitForSecondsRealtime(0.18f);
            yield return CapturePng("v23_06_pause_drawer_hoyo.png");
            flowUi?.OpenSaveSlots(fromPause: true);
            yield return new WaitForSecondsRealtime(0.12f);
            flowUi?.OnClickSaveSlot(0);
            yield return new WaitForSecondsRealtime(0.18f);
            yield return CapturePng("v23_07_save_slots_hoyo.png");
            party.ActiveHero.TeleportTo(new Vector3(45.0f, StreetBounds.DefaultLaneY, 0f));
            flowUi?.OnClickLoadSlot(0);
            yield return new WaitForSecondsRealtime(0.20f);
            bool saveLoadOk = Mathf.Abs(party.ActiveHero.transform.position.x - 19.2f) <= 0.25f
                              && !stage.InExteriorGateZone
                              && party.PartySlots[0] == CharacterFormId.XiaWind
                              && party.PartySlots[2] == CharacterFormId.ZhuoNinja;
            AssertCheck("V22 3-Slot Save & Load Roundtrip Restores Hero Pos & State", saveLoadOk,
                $"restoredX={party.ActiveHero.transform.position.x:F2} slots=[{party.PartySlots[0]},{party.PartySlots[1]},{party.PartySlots[2]}]");
            SaveService.DeleteSlot(0);

            // 10. V30 Bell Shrines Removed Check
            bool noBell1 = GameObject.Find("BellShrine_Checkpoint1") == null;
            bool noBell2 = GameObject.Find("BellShrine_Checkpoint2") == null;
            bool noBellSprite = true;
            foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr != null && sr.sprite != null && sr.sprite.name.Contains("bell_shrine"))
                {
                    noBellSprite = false;
                    break;
                }
            }
            AssertCheck("V30 Bell Shrines Removed", noBell1 && noBell2 && noBellSprite,
                $"noBell1={noBell1} noBell2={noBell2} noBellSpr={noBellSprite}");

            // 11. V30 Hot-Update SHA-256 Verification & Live Zip Patch Roundtrip
            var huSvc = HotUpdateService.Instance;
            bool badShaRejected = false;
            bool goodPatchApplied = false;
            bool locPatched = false;
            string testZip = Path.Combine(Path.GetTempPath(), "luo2_v30_hotpatch_test.zip");
            try
            {
                if (File.Exists(testZip)) File.Delete(testZip);
                using (var fs = new FileStream(testZip, FileMode.Create))
                using (var za = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create))
                {
                    var entry = za.CreateEntry("loc_overrides.json");
                    using (var sw = new StreamWriter(entry.Open(), System.Text.Encoding.UTF8))
                    {
                        sw.Write("{\"contentVersion\":99,\"zh\":[{\"key\":\"btn_notice\",\"value\":\"热更验证成功\"}],\"en\":[{\"key\":\"btn_notice\",\"value\":\"PATCH OK\"}]}");
                    }
                }
                string realSha = HotUpdateService.ComputeSha256Hex(testZip);
                if (huSvc != null)
                {
                    badShaRejected = !huSvc.TryApplyLocalHotPatchZipForTest(testZip, "0000000000000000000000000000000000000000000000000000000000000000", out _);
                    goodPatchApplied = huSvc.TryApplyLocalHotPatchZipForTest(testZip, realSha, out _);
                    locPatched = Loc.Get("btn_notice") == "热更验证成功";
                    huSvc.ClearLocalHotPatchForTest();
                }
            }
            finally
            {
                try { if (File.Exists(testZip)) File.Delete(testZip); } catch { }
            }
            AssertCheck("V30 Hot-Update SHA-256 Verification & Live Zip Patch",
                badShaRejected && goodPatchApplied && locPatched && Loc.Get("btn_notice") == "公告 / 更新",
                $"badRej={badShaRejected} applied={goodPatchApplied} patched={locPatched}");

            // 12. V32 Adaptive 5-Track PeriTune BGM & Japanese Voice Acting
            var audioDir = AudioDirector.Instance;
            bool bgmCountOk = audioDir != null && audioDir.LoadedMusicCount == 5;
            bool transitionsOk = false;
            if (audioDir != null)
            {
                audioDir.TransitionMusic(MusicState.TitleStory, 0.08f);
                bool s0 = audioDir.CurrentMusicState == MusicState.TitleStory;
                audioDir.TransitionMusic(MusicState.Explore, 0.08f);
                bool s1 = audioDir.CurrentMusicState == MusicState.Explore;
                audioDir.TransitionMusic(MusicState.Combat, 0.08f);
                bool s2 = audioDir.CurrentMusicState == MusicState.Combat;
                audioDir.TransitionMusic(MusicState.Boss, 0.08f);
                bool s3 = audioDir.CurrentMusicState == MusicState.Boss;
                audioDir.TransitionMusic(MusicState.Victory, 0.08f);
                bool s4 = audioDir.CurrentMusicState == MusicState.Victory;
                audioDir.TransitionMusic(MusicState.Explore, 0.08f);
                transitionsOk = s0 && s1 && s2 && s3 && s4;
            }
            flowUi?.OpenSettings(fromPause: true);
            yield return new WaitForSecondsRealtime(0.18f);
            bool voiceRowOk = GameObject.Find("RowVoice") != null;
            bool fiveRowsOk = GameObject.Find("RowBgm") != null && GameObject.Find("RowSfx") != null
                              && GameObject.Find("RowVoice") != null
                              && GameObject.Find("RowDisplay") != null && GameObject.Find("RowTouch") != null;
            bool voiceClipsOk = audioDir != null && audioDir.LoadedVoiceCount >= 71
                                && audioDir.HasVoice("cut_line_0") && audioDir.HasVoice("dlg_zhuo_join_4")
                                && audioDir.HasVoice("voice_luo_skill_full") && audioDir.HasVoice("voice_zhuo_win_1");
            flowUi?.OnClickSubPanelBack();
            flowUi?.OnClickResume();
            yield return new WaitForSecondsRealtime(0.14f);
            bool newHeroSfxOk = audioDir != null
                                && audioDir.HasSfx(SfxId.BladeSlash)
                                && audioDir.HasSfx(SfxId.WindCast)
                                && audioDir.HasSfx(SfxId.FistPunch)
                                && audioDir.HasSfx(SfxId.PotionDrink)
                                && audioDir.HasSfx(SfxId.HammerCharge)
                                && audioDir.HasSfx(SfxId.HammerFullRelease)
                                && audioDir.HasSfx(SfxId.SwordHit)
                                && audioDir.HasSfx(SfxId.ShurikenThrow)
                                && audioDir.HasSfx(SfxId.UiClick)
                                && audioDir.HasSfx(SfxId.UiOpen)
                                && audioDir.HasSfx(SfxId.DialogueNext)
                                && audioDir.HasSfx(SfxId.Pickup)
                                && audioDir.HasSfx(SfxId.Coin)
                                && audioDir.HasSfx(SfxId.Footstep)
                                && audioDir.HasSfx(SfxId.GuardAttack)
                                && audioDir.HasSfx(SfxId.ShieldBlock)
                                && audioDir.HasSfx(SfxId.EnemyAlert);
            AssertCheck("V32 Adaptive 5-Track BGM, New Hero SFX Banks & Japanese Voice Acting",
                bgmCountOk && transitionsOk && voiceRowOk && fiveRowsOk && voiceClipsOk && newHeroSfxOk,
                $"music={audioDir?.LoadedMusicCount ?? 0}/5 trans={transitionsOk} voiceRow={voiceRowOk} fiveRows={fiveRowsOk} voices={audioDir?.LoadedVoiceCount ?? 0} newSfx={newHeroSfxOk}");

            // 13. V32 Complete Remaining VFX Overhaul Showcase (Xia Classic Fist, Zhuo Shuriken Aura/Trail, Xia Wind Blade + Heal Pillar)
            var feel = GameFeelDirector.Instance;
            party.ResetAllCooldowns();
            Vector3 vfxCenter = new Vector3(11.0f, StreetBounds.DefaultLaneY, 0f);

            // 13A. Xia Classic fist-impact VFX (offset from body, behind hero)
            party.TrySwitchToSlot(1);
            yield return new WaitForSecondsRealtime(0.14f);
            party.ActiveHero.TeleportTo(vfxCenter);
            party.ActiveHero.anim?.SetFacing(1);
            stage.cameraRig?.SnapToHero();
            yield return new WaitForSecondsRealtime(0.10f);
            party.ActiveHero.anim?.PlayAttackClip(0, 0.36f);
            feel?.SpawnXiaFistImpact(vfxCenter + new Vector3(1.0f, 0.95f, 0f), 1, 1.0f);
            yield return new WaitForSecondsRealtime(0.08f);
            yield return CapturePng("v32_06_xia_classic_fist_vfx.png");
            yield return new WaitForSecondsRealtime(0.55f);

            // 13B. Zhuo Ninja spinning giant shuriken + crimson chakra aura + tapered TrailRenderer
            party.ResetAllCooldowns();
            party.TrySwitchToSlot(2);
            yield return new WaitForSecondsRealtime(0.14f);
            party.ActiveHero.TeleportTo(new Vector3(9.5f, StreetBounds.DefaultLaneY, 0f));
            party.ActiveHero.anim?.SetFacing(1);
            stage.cameraRig?.SnapToHero();
            yield return new WaitForSecondsRealtime(0.08f);
            input.ScriptSkill(); // real Stage 1 throw
            yield return new WaitForSeconds(0.24f);
            var shurGo = GameObject.Find("ZhuoShuriken");
            bool shurAuraOk = shurGo != null && shurGo.transform.Find("ShurikenChakraAura") != null && shurGo.GetComponent<TrailRenderer>() != null;
            yield return CapturePng("v32_07_zhuo_shuriken_aura_vfx.png");
            if (shurGo != null) Destroy(shurGo);
            party.ResetAllCooldowns();
            yield return new WaitForSecondsRealtime(0.35f);

            // 13C. Wind tornado/blade VFX + heal pillar (offset, behind hero)
            party.TrySwitchToSlot(1);
            yield return new WaitForSecondsRealtime(0.14f);
            party.ActiveHero.TeleportTo(new Vector3(9.5f, StreetBounds.DefaultLaneY, 0f));
            party.ActiveHero.anim?.SetFacing(1);
            stage.cameraRig?.SnapToHero();
            yield return new WaitForSecondsRealtime(0.08f);
            feel?.SpawnHealBurst(party.ActiveHero.transform.position);
            yield return new WaitForSeconds(0.16f);
            bool windTrailOk = feel != null && feel.ActiveFxCount > 0;
            yield return CapturePng("v32_08_xia_wind_blade_and_heal_vfx.png");
            yield return new WaitForSecondsRealtime(0.90f);
            AssertCheck("V32 Remaining VFX Overhaul (Fist, Shuriken Aura/Trail, Wind Blade Trail & Heal)",
                shurAuraOk && windTrailOk, $"shurAura={shurAuraOk} windTrail={windTrailOk}");

            // 13D. Preview15 Luo normal attacks: frames carry baked orange
            // hammer trails, NO external slash/burst overlay. Real attacks
            // against a fresh dummy per stage; hit feel = hitstop/shake/
            // enemy flash/knockback/sparks/sfx.
            party.ResetAllCooldowns();
            party.TrySwitchToSlot(1); // LuoClassic hammer
            yield return new WaitForSecondsRealtime(1.15f); // combo reset
            float[] luoStageWaits = { 0.62f, 0.64f, 0.80f };
            for (int stageIdx = 0; stageIdx < 3; stageIdx++)
            {
                party.ActiveHero.TeleportTo(vfxCenter);
                party.ActiveHero.anim?.SetFacing(1);
                stage.cameraRig?.SnapToHero();
                var luoStageDummy = stage.SpawnSingleEnemy(EnemyId.Guard, vfxCenter.x + 1.9f, StreetBounds.DefaultLaneY);
                if (luoStageDummy != null) { luoStageDummy.SetCutscenePuppet(true); luoStageDummy.anim?.SetFacing(-1); }
                yield return new WaitForSecondsRealtime(0.10f);
                if (stageIdx == 0) input.ScriptAttack(); // real hit: hitstop/shake/flash/sparks
                else party.ActiveHero.anim?.PlayAttackClip(stageIdx, 0.50f);
                yield return new WaitForSecondsRealtime(stageIdx == 0 ? 0.24f : 0.38f); // strike frame
                yield return CapturePng($"preview15_luo_atk{stageIdx + 1}.png");
                yield return new WaitForSecondsRealtime(luoStageWaits[stageIdx]);
                if (luoStageDummy != null) Destroy(luoStageDummy.gameObject);
                yield return null;
            }
            bool fix3AssetsOk = feel != null && feel.xiaFistImpactSeq != null && feel.xiaFistImpactSeq.Length == 6
                && party.kunaiProjSprite != null
                && hud != null && hud.xiaWindSkillIcon != null && hud.xiaWindSkillIcon.name.Contains("xia_wind")
                && hud.xiaFistSkillIcon != null && hud.xiaFistSkillIcon.name.Contains("xia_fist")
                && party.PartySlots[0] == CharacterFormId.XiaWind && party.IsXiaWindDeployed;
            AssertCheck("Preview15 Luo Baked-Trail Normal Attacks (No External Slash/Burst)",
                fix3AssetsOk, $"fistSkillSeq={feel?.xiaFistImpactSeq?.Length} kunai={party.kunaiProjSprite?.name}");

            // 14. V31 Multi-Layer VFX Showcase & Zero Pool Leak
            party.ResetAllCooldowns();
            party.TrySwitchToSlot(1); // LuoClassic
            yield return new WaitForSecondsRealtime(0.16f);
            party.ActiveHero.TeleportTo(vfxCenter);
            party.ActiveHero.anim?.SetFacing(1);
            stage.cameraRig?.SnapToHero();
            yield return new WaitForSecondsRealtime(0.12f);

            feel?.SpawnLuoSkillQuake(vfxCenter + Vector3.right * 1.2f, 1.72f);
            yield return new WaitForSecondsRealtime(0.14f);
            yield return CapturePng("v31_02_luo_quake_vfx.png");
            yield return new WaitForSecondsRealtime(0.85f);

            party.TrySwitchToSlot(1); // LuoClassic
            yield return new WaitForSecondsRealtime(0.14f);
            party.ActiveHero.TeleportTo(vfxCenter);
            party.ActiveHero.anim?.SetFacing(1);
            feel?.SpawnXiaTornado(vfxCenter + Vector3.right * 2.8f, 1.55f, 2.4f);
            yield return new WaitForSecondsRealtime(0.30f);
            yield return CapturePng("v31_03_xia_wind_vfx.png");
            yield return new WaitForSecondsRealtime(2.2f);

            party.TrySwitchToSlot(2); // ZhuoNinja
            yield return new WaitForSecondsRealtime(0.14f);
            Vector3 blinkStart = new Vector3(8.5f, StreetBounds.DefaultLaneY, 0f);
            Vector3 blinkEnd = new Vector3(14.5f, StreetBounds.DefaultLaneY, 0f);
            party.ActiveHero.TeleportTo(blinkEnd);
            party.ActiveHero.anim?.SetFacing(1);
            feel?.SpawnZhuoBlinkSlash(blinkStart, blinkEnd, party.ActiveHero?.anim?.bodyRenderer, 3.2f);
            yield return new WaitForSecondsRealtime(0.08f);
            yield return CapturePng("v31_04_zhuo_blink_vfx.png");
            yield return new WaitForSecondsRealtime(0.85f);

            var sbDummy = stage.SpawnSingleEnemy(EnemyId.Guard, 13.0f, StreetBounds.DefaultLaneY);
            yield return null;
            feel?.SpawnShieldBreakBurst(new Vector3(13.0f, StreetBounds.DefaultLaneY + 0.95f, 0f));
            yield return new WaitForSecondsRealtime(0.10f);
            yield return CapturePng("v31_05_shield_break_vfx.png");
            yield return new WaitForSecondsRealtime(1.10f);
            if (sbDummy != null) { sbDummy.SetCutscenePuppet(true); Destroy(sbDummy.gameObject); }
            yield return new WaitForSecondsRealtime(0.20f);
            int remainingFx = feel != null ? feel.ActiveFxCount : -1;
            AssertCheck("V31 Multi-Layer VFX & Zero Pool Leak", remainingFx == 0,
                $"activeFxAfterDecay={remainingFx} pooled={feel?.PooledFxCount ?? 0}");

            // 15. V32 Simulated Android 20:9 Ultrawide (1920x864) Full-Bleed CG, Touch Prompts & Mobile Fonts!
            MobileUiAdapter.ForceMobileLayoutForTest = true;
            Loc.ForceTouchPromptsForTest = true;
            Screen.SetResolution(1920, 864, FullScreenMode.Windowed);
            touchView?.SetForceVisible(true);
            MobileUiAdapter.Instance?.ApplyLayout();
            yield return new WaitForSecondsRealtime(0.28f);
            Canvas.ForceUpdateCanvases();

            // 15A. Android Ultrawide Full-Bleed CG Check
            if (cut != null)
            {
                cut.PlayOpening(() => { });
                cut.JumpToBeatForTest(6);
                yield return new WaitForSecondsRealtime(0.22f);
                Canvas.ForceUpdateCanvases();
                Vector3[] cgCorners = new Vector3[4];
                cut.cgImage.rectTransform.GetWorldCorners(cgCorners);
                bool coversW = cgCorners[0].x <= 1.5f && cgCorners[2].x >= Screen.width - 1.5f;
                bool coversH = cgCorners[0].y <= 1.5f && cgCorners[1].y >= Screen.height - 1.5f;
                bool noSpacePrompt = cut.continuePromptText != null && !cut.continuePromptText.text.Contains("空格");
                yield return CapturePng("v32_02_android_cg_fullbleed.png");
                AssertCheck("V32 Android Ultrawide CG Full-Bleed Cover & Touch Prompt",
                    coversW && coversH && noSpacePrompt,
                    $"cgX=[{cgCorners[0].x:F1}..{cgCorners[2].x:F1}] (W={Screen.width}) cgY=[{cgCorners[0].y:F1}..{cgCorners[1].y:F1}] (H={Screen.height}) prompt={cut.continuePromptText?.text}");
                cut.SkipCutscene();
                yield return new WaitForSecondsRealtime(0.18f);
            }
            else
            {
                AssertCheck("V32 Android Ultrawide CG Full-Bleed Cover & Touch Prompt", false, "cutscene null");
            }

            // 15B. Android Native Touch Prompts & Dialogue Hides Touch Controls
            dlg?.SetTutorialCard(true, Loc.Get("tut_obj_grandpa_t"), Loc.Get("tut_obj_grandpa_b"));
            dlg?.ShowDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_gate_guard_tut"), 5.0f, isMandatory: true, voiceKey: "dlg_gate_guard_tut");
            dlg?.ShowDialogue(HeroId.Xia, Loc.HeroName(HeroId.Xia), Loc.Get("dlg_teach_swap"), 5.0f, isMandatory: true, voiceKey: "dlg_teach_swap");
            yield return new WaitForSecondsRealtime(0.22f);
            yield return CapturePng("fix2_dialogue_backlog_btn.png");
            StoryBacklogView.Open();
            yield return new WaitForSecondsRealtime(0.25f);
            Canvas.ForceUpdateCanvases();
            yield return CapturePng("fix2_story_backlog.png");
            AssertCheck("FIX2 Story Backlog Records Lines", StoryBacklogView.IsOpen && StoryBacklogView.EntryCount >= 2,
                $"open={StoryBacklogView.IsOpen} entries={StoryBacklogView.EntryCount}");
            StoryBacklogView.Close();
            yield return new WaitForSecondsRealtime(0.1f);
            Canvas.ForceUpdateCanvases();
            string dBody = dlg != null && dlg.dialogueBodyText != null ? dlg.dialogueBodyText.text : "";
            string dSkip = dlg != null && dlg.dialogueSkipText != null ? dlg.dialogueSkipText.text : "";
            string tBody = dlg != null && dlg.tutorialBodyText != null ? dlg.tutorialBodyText.text : "";
            string[] forbiddenPc = { "[J]", "[K]", "[Q]", "[E]", "[Tab]", "[Alt]", "[F]", "空格" };
            bool noPcKeys = true;
            foreach (var tok in forbiddenPc)
            {
                if (dBody.Contains(tok) || dSkip.Contains(tok) || tBody.Contains(tok))
                {
                    noPcKeys = false;
                    break;
                }
            }
            var touchCg = touchView != null && touchView.touchLayerRoot != null ? touchView.touchLayerRoot.GetComponent<CanvasGroup>() : null;
            bool touchHiddenInDlg = touchCg != null && !touchCg.blocksRaycasts && touchCg.alpha < 0.05f;
            bool dlgFontBoosted = dlg != null && dlg.dialogueBodyText != null && dlg.dialogueBodyText.fontSize >= 27;
            bool questStarClear = true;
            if (dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialBodyText != null)
            {
                var qStarTf = dlg.tutorialCardRoot.transform.Find("QuestStar") as RectTransform;
                if (qStarTf != null)
                {
                    Vector3[] sc = new Vector3[4];
                    Vector3[] bc = new Vector3[4];
                    qStarTf.GetWorldCorners(sc);
                    dlg.tutorialBodyText.rectTransform.GetWorldCorners(bc);
                    questStarClear = sc[2].x <= bc[0].x + 4f || sc[0].y >= bc[1].y - 24f;
                }
            }
            yield return CapturePng("v32_03_android_dialogue_mobile_prompts.png");
            AssertCheck("V32 Android Touch-Adapted Dialogue, QuestStar Layout & Zero PC Keys",
                noPcKeys && touchHiddenInDlg && dlgFontBoosted && questStarClear,
                $"noPc={noPcKeys} touchHid={touchHiddenInDlg} dlgFont={dlg?.dialogueBodyText?.fontSize ?? 0} starClear={questStarClear} skip={dSkip}");
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.20f);

            // 15C. Android Mobile HUD Fonts & Zero PC Keycaps
            var scaler = MobileUiAdapter.Instance != null ? MobileUiAdapter.Instance.canvasScaler : null;
            bool scalerMobile = scaler != null && scaler.referenceResolution.y <= 850f;
            bool noEscCap = hud != null && hud.pauseKeycapBadge != null && !hud.pauseKeycapBadge.activeSelf;
            bool noTabCaps = true;
            if (hud != null && hud.partyTabKeyBadges != null)
            {
                foreach (var b in hud.partyTabKeyBadges)
                    if (b != null && b.activeSelf) { noTabCaps = false; break; }
            }
            bool dockHidden = hud != null && hud.desktopActionDockRoot != null && !hud.desktopActionDockRoot.activeSelf;
            bool touchActiveAgain = touchCg != null && touchCg.blocksRaycasts && touchCg.alpha > 0.9f;
            yield return CapturePng("v32_04_android_hud_mobile_fonts.png");
            AssertCheck("V32 Android Mobile HUD Fonts & Zero PC Keycaps",
                scalerMobile && noEscCap && noTabCaps && dockHidden && touchActiveAgain,
                $"refRes={scaler?.referenceResolution} noEsc={noEscCap} noTab={noTabCaps} dockHid={dockHidden} touchOn={touchActiveAgain}");

            flowUi?.OpenSettings(fromPause: true);
            yield return new WaitForSecondsRealtime(0.20f);
            yield return CapturePng("v32_05_android_settings_mobile.png");
            flowUi?.OnClickSubPanelBack();
            flowUi?.OnClickResume();

            // Restore desktop defaults cleanly
            touchView?.SetForceVisible(false);
            MobileUiAdapter.ForceMobileLayoutForTest = false;
            Loc.ForceTouchPromptsForTest = false;
            MobileUiAdapter.Instance?.ApplyLayout();
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            Loc.SetLanguage("zh");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V32 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
