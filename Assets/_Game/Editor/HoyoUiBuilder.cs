using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;
using Luo2.UI;

namespace Luo2.Editor
{
    /// <summary>
    /// V22 Complete UI & Layout Rewrite — Genshin Impact (原神) × Honkai: Star Rail (崩坏：星穹铁道).
    /// Replaces ALL legacy dark-comic brass-bevel panels, thick outlines, and boxed layouts with:
    /// - Translucent astral slate glass + champagne gold hairlines + warm ivory capsule buttons
    /// - Circular masked portrait medallions + borderless gradient dialogue/quest/zone ribbons
    /// - Upright geometric sans-serif typography (Dengb.ttf) with subtle soft drop shadows
    /// </summary>
    internal static class HoyoUiBuilder
    {
        private const string HoyoDir = "Assets/_Game/Art/UI/Hoyo/";

        private static readonly Color AstralSlateBg = new Color(0.07f, 0.09f, 0.15f, 0.94f);
        private static readonly Color ChampagneGold = new Color(0.90f, 0.81f, 0.58f, 1f);
        private static readonly Color SoftGoldLine = new Color(0.90f, 0.81f, 0.58f, 0.52f);
        private static readonly Color IvoryText = new Color(0.96f, 0.95f, 0.92f, 1f);
        private static readonly Color DarkInkText = new Color(0.14f, 0.17f, 0.23f, 1f);
        private static readonly Color MutedLightText = new Color(0.76f, 0.80f, 0.88f, 0.92f);
        private static readonly Color CoralDangerText = new Color(0.96f, 0.60f, 0.56f, 1f);
        private static readonly Color EmeraldHp = new Color(0.52f, 0.88f, 0.32f, 1f);
        private static readonly Color AstralCyan = new Color(0.36f, 0.87f, 0.99f, 1f);
        private static readonly Color SoftShadowColor = new Color(0.02f, 0.03f, 0.08f, 0.90f);

        private static Sprite Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);

        public static void BuildAdaptiveCanvasUi(GameObject systemsGo, Font font, Sprite circleSpr, Sprite ringSpr,
            Sprite softGlowSpr, Material additiveVfxMat, HeroPartyDirector party)
        {
            // Character portraits & existing game icons
            Sprite luoPort = Load("Assets/_Game/Art/UI/portrait_luo.png");
            Sprite luoRagePort = Load("Assets/_Game/Art/UI/portrait_luo_rage.png");
            Sprite xiaPort = Load("Assets/_Game/Art/UI/portrait_xia.png");
            Sprite wuPort = Load("Assets/_Game/Art/UI/portrait_wushurui.png");
            Sprite tricksterPort = Load("Assets/_Game/Art/UI/portrait_trickster.png");
            Sprite guardPort = Load("Assets/_Game/Art/UI/portrait_guard.png");
            Sprite iconPotion = Load("Assets/_Game/Art/UI/icon_potion.png");
            Sprite iconJump = Load("Assets/_Game/Art/UI/icon_jump.png");
            Sprite iconSwap = Load("Assets/_Game/Art/UI/icon_swap.png");
            Sprite vignetteSpr = Load("Assets/_Game/Art/UI/ui_vignette.png");

            // Brand-new HoYoverse UI Sprite Kit
            Sprite panelGlass = Load(HoyoDir + "hoyo_panel_glass.png");
            Sprite panelCard = Load(HoyoDir + "hoyo_panel_card.png");
            Sprite btnIvory = Load(HoyoDir + "hoyo_btn_ivory.png");
            Sprite btnSlate = Load(HoyoDir + "hoyo_btn_slate.png");
            Sprite circleRing = Load(HoyoDir + "hoyo_circle_ring.png");
            Sprite circleFill = Load(HoyoDir + "hoyo_circle_fill.png");
            Sprite barTrack = Load(HoyoDir + "hoyo_bar_track.png");
            Sprite barFill = Load(HoyoDir + "hoyo_bar_fill.png");
            Sprite starDiamond = Load(HoyoDir + "hoyo_star_diamond.png");
            Sprite gradBottom = Load(HoyoDir + "hoyo_grad_bottom.png");
            Sprite gradLeft = Load(HoyoDir + "hoyo_grad_left.png");
            Sprite gradRight = Load(HoyoDir + "hoyo_grad_right.png");
            Sprite keycapPill = Load(HoyoDir + "hoyo_keycap_pill.png");
            Sprite iconMenu = Load(HoyoDir + "hoyo_icon_menu.png");
            Sprite iconClose = Load(HoyoDir + "hoyo_icon_close.png");
            Sprite iconDodge = Load(HoyoDir + "hoyo_icon_dodge.png");
            Sprite iconAttack = Load(HoyoDir + "hoyo_icon_attack.png");

            var canvasGo = new GameObject("AdaptiveGameCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Subtle ambient edge vignette behind safe-area HUD
            var vigRt = CreateRect("DuskVignette", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var vigImg = vigRt.gameObject.AddComponent<Image>();
            vigImg.sprite = vignetteSpr;
            vigImg.color = new Color(1f, 1f, 1f, 0.50f);
            vigImg.raycastTarget = false;

            var atm = systemsGo.AddComponent<ImmersionAtmosphereDirector>();
            atm.vignetteOverlay = vigImg;
            atm.moteSprite = softGlowSpr;
            atm.moteMaterial = additiveVfxMat;
            atm.moteCount = 24;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeFitter = safeGo.AddComponent<SafeAreaFitter>();
            safeFitter.minHorizontalInsetPx = 28f;
            safeFitter.minVerticalInsetPx = 16f;

            // =========================================================================
            // 1. HUD ROOT (Genshin × Star Rail spatial layout)
            // =========================================================================
            var hudGo = CreateRect("HudRoot", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hud = hudGo.gameObject.AddComponent<HudView>();
            hud.luoPortrait = luoPort;
            hud.luoRagePortrait = luoRagePort;
            hud.xiaPortrait = xiaPort;

            // --- 1A. Top-Left Menu Medallion + Zone Ribbon ---
            var menuBtnRt = CreateRect("BtnMenuPause", hudGo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -14f), new Vector2(54f, 54f));
            menuBtnRt.pivot = new Vector2(0f, 1f);
            var menuBg = menuBtnRt.gameObject.AddComponent<Image>();
            menuBg.sprite = circleRing;
            menuBg.color = Color.white;
            menuBg.raycastTarget = true;
            var menuBtn = menuBtnRt.gameObject.AddComponent<Button>();
            menuBtn.targetGraphic = menuBg;
            AddIcon(menuBtnRt, "MenuGlyph", iconMenu, new Vector2(28f, 28f), Vector2.zero, IvoryText);
            hud.pauseButton = menuBtn;

            CreateKeycap(hudGo, keycapPill, font, "ESC", new Vector2(0f, 1f), new Vector2(43f, -72f), new Vector2(46f, 20f));

            var zoneRibbon = CreateImageRect("ZoneRibbon", hudGo, gradLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(82f, -20f), new Vector2(280f, 40f), sliced: false);
            zoneRibbon.pivot = new Vector2(0f, 1f);
            AddIcon(zoneRibbon, "ZoneStar", starDiamond, new Vector2(14f, 14f), new Vector2(-120f, 0f), ChampagneGold);
            hud.locationNameText = CreateText("LocationName", zoneRibbon, font, 19, TextAnchor.MiddleLeft, IvoryText,
                new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(236f, 34f), shadow: true);
            hud.locationNameText.rectTransform.pivot = new Vector2(0f, 0.5f);
            hud.locationNameText.text = Loc.Get("loc_gate_out");

            // --- 1B. Top-Center Borderless Genshin Boss Bar ---
            var bossRoot = CreateRect("BossHudRoot", hudGo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(680f, 68f));
            bossRoot.pivot = new Vector2(0.5f, 1f);
            hud.bossBarRoot = bossRoot.gameObject;

            var bNameRow = CreateRect("BossNameRow", bossRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(640f, 30f));
            bNameRow.pivot = new Vector2(0.5f, 1f);
            hud.bossNameText = CreateText("BossName", bNameRow, font, 24, TextAnchor.MiddleCenter, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 30f), shadow: true);
            hud.bossNameText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            CreateSolidRect("BossWingL", bNameRow, SoftGoldLine, new Vector2(0.5f, 0.5f), new Vector2(-190f, 0f), new Vector2(160f, 1.5f));
            CreateSolidRect("BossWingR", bNameRow, SoftGoldLine, new Vector2(0.5f, 0.5f), new Vector2(190f, 0f), new Vector2(160f, 1.5f));
            AddIcon(bNameRow, "BossStarL", starDiamond, new Vector2(14f, 14f), new Vector2(-102f, 0f), ChampagneGold);
            AddIcon(bNameRow, "BossStarR", starDiamond, new Vector2(14f, 14f), new Vector2(102f, 0f), ChampagneGold);

            var bHpTrack = CreateImageRect("BossHpTrack", bossRoot, barTrack, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(640f, 16f), sliced: true);
            bHpTrack.pivot = new Vector2(0.5f, 1f);
            var bGhost = CreateFillBar("BossHpGhost", bHpTrack, barFill, new Color(1f, 0.94f, 0.86f, 0.82f), 632f, 10f);
            hud.bossHpGhostFillImg = bGhost;
            var bFill = CreateFillBar("BossHpFill", bHpTrack, barFill, new Color(0.90f, 0.28f, 0.26f, 1f), 632f, 10f);
            hud.bossHpFillImg = bFill;
            bossRoot.gameObject.SetActive(false);

            // --- 1C. Transient Callout Banner ---
            var calloutRoot = CreateImageRect("CombatCalloutRoot", hudGo, gradLeft, new Color(0.08f, 0.11f, 0.18f, 0.0f),
                new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(820f, 52f), sliced: false);
            calloutRoot.pivot = new Vector2(0.5f, 1f);
            hud.calloutRoot = calloutRoot.gameObject;
            var callBg = CreateSolidRect("CalloutBand", calloutRoot, new Color(0.06f, 0.08f, 0.14f, 0.52f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 44f));
            CreateSolidRect("CallLineTop", callBg, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(460f, 1.5f));
            CreateSolidRect("CallLineBot", callBg, SoftGoldLine, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(460f, 1.5f));
            hud.calloutText = CreateText("CombatCallout", calloutRoot, font, 28, TextAnchor.MiddleCenter, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 44f), shadow: true);
            hud.calloutText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            calloutRoot.gameObject.SetActive(false);

            // --- 1D. Bottom-Center Genshin Active Character Vitality & Stamina ---
            var vitalsRoot = CreateRect("ActiveVitalsRoot", hudGo, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(400f, 62f));
            vitalsRoot.pivot = new Vector2(0.5f, 0f);
            hud.activeVitalsRoot = vitalsRoot.gameObject;

            hud.activeHeroNameText = CreateText("ActiveHeroName", vitalsRoot, font, 20, TextAnchor.MiddleLeft, IvoryText,
                new Vector2(0f, 1f), new Vector2(6f, -2f), new Vector2(200f, 26f), shadow: true);
            hud.activeHeroNameText.rectTransform.pivot = new Vector2(0f, 1f);
            hud.activeHeroNameText.text = Loc.HeroName(HeroId.Xia);

            hud.hpNumberText = CreateText("HpNumbers", vitalsRoot, font, 18, TextAnchor.MiddleRight, new Color(0.92f, 0.90f, 0.84f, 0.96f),
                new Vector2(1f, 1f), new Vector2(-6f, -3f), new Vector2(180f, 24f), shadow: true);
            hud.hpNumberText.rectTransform.pivot = new Vector2(1f, 1f);
            hud.hpNumberText.text = "180 / 180";

            var hpTrack = CreateImageRect("HpTrack", vitalsRoot, barTrack, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(396f, 14f), sliced: true);
            hpTrack.pivot = new Vector2(0.5f, 1f);
            hud.hpGhostFillImg = CreateFillBar("HpGhostFill", hpTrack, barFill, new Color(1f, 0.96f, 0.88f, 0.82f), 388f, 8f);
            hud.hpFillImg = CreateFillBar("HpMainFill", hpTrack, barFill, EmeraldHp, 388f, 8f);

            var dashTrack = CreateImageRect("DashStaminaTrack", vitalsRoot, barTrack, new Color(1f, 1f, 1f, 0.88f),
                new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(208f, 8f), sliced: true);
            dashTrack.pivot = new Vector2(0.5f, 1f);
            hud.dashBarRoot = dashTrack.gameObject;
            hud.dashChargeImgs = new Image[1];
            hud.dashChargeImgs[0] = CreateFillBar("DashPip_0", dashTrack, barFill, AstralCyan, 202f, 4f);
            dashTrack.gameObject.SetActive(false);

            // --- 1E. Right-Center Genshin Vertical Party Roster (Row 0 = Xia, Row 1 = Luo) ---
            var partyRoot = CreateRect("PartyRosterRoot", hudGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 118f), new Vector2(252f, 166f));
            partyRoot.pivot = new Vector2(1f, 0.5f);
            hud.partyListRoot = partyRoot.gameObject;
            hud.partyRowButtons = new Button[2];
            hud.partyPortraits = new Image[2];
            hud.partyRingBorders = new Image[2];
            hud.partyActiveMarkers = new GameObject[2];
            hud.partyNameTexts = new Text[2];
            hud.partyHpFillImgs = new Image[2];
            hud.partySwapCdOverlays = new Image[2];
            hud.partyTabKeyBadges = new GameObject[2];

            for (int i = 0; i < 2; i++)
            {
                float rowY = i == 0 ? 0f : -88f;
                Sprite initPort = i == 0 ? xiaPort : luoPort;
                string initName = Loc.HeroName(i == 0 ? HeroId.Xia : HeroId.Luo);

                var rowRt = CreateImageRect($"PartyRow_{i}", partyRoot, gradRight, Color.white,
                    new Vector2(1f, 1f), new Vector2(0f, rowY), new Vector2(246f, 68f), sliced: false);
                rowRt.pivot = new Vector2(1f, 1f);
                rowRt.GetComponent<Image>().raycastTarget = true;
                var rowBtn = rowRt.gameObject.AddComponent<Button>();
                rowBtn.transition = Selectable.Transition.None;
                rowBtn.targetGraphic = rowRt.GetComponent<Image>();
                hud.partyRowButtons[i] = rowBtn;

                // Active gold star diamond marker on left
                var markerGo = CreateImageRect("ActiveMarker", rowRt, starDiamond, ChampagneGold,
                    new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(16f, 16f), sliced: false);
                markerGo.pivot = new Vector2(0.5f, 0.5f);
                hud.partyActiveMarkers[i] = markerGo.gameObject;

                // Hero name + slim HP bar left of circular portrait
                var pName = CreateText("HeroName", rowRt, font, 19, TextAnchor.MiddleRight, IvoryText,
                    new Vector2(1f, 1f), new Vector2(-80f, -12f), new Vector2(132f, 24f), shadow: true);
                pName.rectTransform.pivot = new Vector2(1f, 1f);
                pName.text = initName;
                hud.partyNameTexts[i] = pName;

                var pTrack = CreateImageRect("MiniHpTrack", rowRt, barTrack, new Color(1f, 1f, 1f, 0.85f),
                    new Vector2(1f, 0f), new Vector2(-80f, 16f), new Vector2(118f, 8f), sliced: true);
                pTrack.pivot = new Vector2(1f, 0f);
                hud.partyHpFillImgs[i] = CreateFillBar("MiniHpFill", pTrack, barFill, EmeraldHp, 112f, 4f);

                // Circular masked portrait medallion
                var medRt = CreateRect("PortraitMedallion", rowRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-38f, 0f), new Vector2(58f, 58f));
                medRt.pivot = new Vector2(0.5f, 0.5f);
                var pImg = CreateMaskedPortrait(medRt, circleFill, initPort, 50f);
                hud.partyPortraits[i] = pImg;

                var cdRt = CreateRect("SwapCooldownSweep", medRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 50f));
                cdRt.pivot = new Vector2(0.5f, 0.5f);
                var cdImg = cdRt.gameObject.AddComponent<Image>();
                cdImg.sprite = circleFill;
                cdImg.color = new Color(0.05f, 0.07f, 0.12f, 0.72f);
                cdImg.type = Image.Type.Filled;
                cdImg.fillMethod = Image.FillMethod.Radial360;
                cdImg.fillAmount = 0f;
                cdImg.raycastTarget = false;
                hud.partySwapCdOverlays[i] = cdImg;

                var outerRing = CreateImageRect("OuterRingTint", medRt, ringSpr, ChampagneGold,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f), sliced: false);
                outerRing.pivot = new Vector2(0.5f, 0.5f);
                hud.partyRingBorders[i] = outerRing.GetComponent<Image>();

                var tabBadge = CreateKeycap(rowRt, keycapPill, font, "Tab", new Vector2(1f, 0f), new Vector2(-38f, 6f), new Vector2(44f, 19f));
                hud.partyTabKeyBadges[i] = tabBadge.gameObject;
            }
            partyRoot.gameObject.SetActive(false);

            // --- 1F. Bottom-Right Desktop Medallion Action Dock (hidden when Touch UI active) ---
            var dockRoot = CreateRect("DesktopActionDock", hudGo, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(316f, 114f));
            dockRoot.pivot = new Vector2(1f, 0f);
            hud.desktopActionDockRoot = dockRoot.gameObject;

            // Attack Medallion [J] (rightmost, largest)
            var atkMed = CreateImageRect("AttackMedallion", dockRoot, circleRing, Color.white,
                new Vector2(1f, 0f), new Vector2(-44f, 54f), new Vector2(86f, 86f), sliced: false);
            atkMed.pivot = new Vector2(0.5f, 0.5f);
            AddIcon(atkMed, "AttackIcon", iconAttack, new Vector2(48f, 48f), Vector2.zero, IvoryText);
            CreateKeycap(atkMed, keycapPill, font, "J", new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(30f, 20f));
            hud.attackSkillRoot = atkMed.gameObject;
            atkMed.gameObject.SetActive(false);

            // Dodge Medallion [K] (middle, radial CD sweep)
            var dodgeMed = CreateImageRect("DodgeMedallion", dockRoot, circleRing, Color.white,
                new Vector2(1f, 0f), new Vector2(-142f, 46f), new Vector2(70f, 70f), sliced: false);
            dodgeMed.pivot = new Vector2(0.5f, 0.5f);
            AddIcon(dodgeMed, "DodgeIcon", iconDodge, new Vector2(38f, 38f), Vector2.zero, AstralCyan);
            var dCdRt = CreateRect("DodgeCdOverlay", dodgeMed, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
            dCdRt.pivot = new Vector2(0.5f, 0.5f);
            hud.dodgeCdOverlay = dCdRt.gameObject.AddComponent<Image>();
            hud.dodgeCdOverlay.sprite = circleFill;
            hud.dodgeCdOverlay.color = new Color(0.05f, 0.08f, 0.14f, 0.70f);
            hud.dodgeCdOverlay.type = Image.Type.Filled;
            hud.dodgeCdOverlay.fillMethod = Image.FillMethod.Radial360;
            hud.dodgeCdOverlay.fillAmount = 0f;
            hud.dodgeCdOverlay.raycastTarget = false;
            CreateKeycap(dodgeMed, keycapPill, font, "K", new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(30f, 20f));
            hud.dodgeSkillRoot = dodgeMed.gameObject;
            dodgeMed.gameObject.SetActive(false);

            // Potion Medallion [Q] (leftmost, clickable button!)
            var potMed = CreateImageRect("PotionSlot", dockRoot, circleRing, Color.white,
                new Vector2(1f, 0f), new Vector2(-232f, 46f), new Vector2(72f, 72f), sliced: false);
            potMed.pivot = new Vector2(0.5f, 0.5f);
            var potImg = potMed.GetComponent<Image>();
            potImg.raycastTarget = true;
            var potBtn = potMed.gameObject.AddComponent<Button>();
            potBtn.targetGraphic = potImg;
            hud.potionSlotRoot = potMed.gameObject;
            hud.potionHudButton = potBtn;
            var potIc = AddIcon(potMed, "PotionIcon", iconPotion, new Vector2(40f, 40f), new Vector2(0f, 2f), Color.white);
            hud.potionIconImg = potIc;
            var potCntBadge = CreateImageRect("CountBadge", potMed, keycapPill, Color.white,
                new Vector2(1f, 1f), new Vector2(-2f, -2f), new Vector2(36f, 20f), sliced: true);
            potCntBadge.pivot = new Vector2(1f, 1f);
            hud.potionCountText = CreateText("PotionCount", potCntBadge, font, 13, TextAnchor.MiddleCenter, new Color(0.58f, 0.96f, 0.66f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 18f), shadow: false);
            hud.potionCountText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hud.potionCountText.text = "x3";
            CreateKeycap(potMed, keycapPill, font, "Q", new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(30f, 20f));
            potMed.gameObject.SetActive(false);

            // Pooled Floating Combat Text ("格挡!", "破盾!", damage pops)
            var popRoot = CreateRect("FloatingCombatTextRoot", hudGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var popMgr = popRoot.gameObject.AddComponent<FloatingCombatText2D>();
            popMgr.containerRect = popRoot;
            popMgr.font = font;

            // =========================================================================
            // 2. DIALOGUE, QUEST TRACKER, LETTERBOX & BOSS CARD
            // =========================================================================
            var dlgRt = CreateRect("DialogueImmersionLayer", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dlgView = dlgRt.gameObject.AddComponent<DialogueBannerView>();
            dlgView.luoPortrait = luoPort;
            dlgView.luoRagePortrait = luoRagePort;
            dlgView.xiaPortrait = xiaPort;
            dlgView.wuShuruiPortrait = wuPort;
            dlgView.tricksterPortrait = tricksterPort;
            dlgView.guardPortrait = guardPort;

            var topBar = CreateSolidRect("LetterboxTop", canvasGo.transform, new Color(0.02f, 0.03f, 0.05f, 0.96f),
                new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = Vector2.zero;
            topBar.SetSiblingIndex(1);
            dlgView.topLetterboxBar = topBar;

            var botBar = CreateSolidRect("LetterboxBottom", canvasGo.transform, new Color(0.02f, 0.03f, 0.05f, 0.96f),
                new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            botBar.anchorMin = new Vector2(0f, 0f);
            botBar.anchorMax = new Vector2(1f, 0f);
            botBar.pivot = new Vector2(0.5f, 0f);
            botBar.sizeDelta = Vector2.zero;
            botBar.SetSiblingIndex(2);
            dlgView.bottomLetterboxBar = botBar;

            // Borderless HSR Boss Intro Band
            var bossCard = CreateSolidRect("BossIntroCard", dlgRt, new Color(0.05f, 0.07f, 0.13f, 0.86f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(1180f, 136f));
            bossCard.pivot = new Vector2(0.5f, 0.5f);
            CreateSolidRect("BossCardLineTop", bossCard, SoftGoldLine, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(880f, 1.5f));
            CreateSolidRect("BossCardLineBot", bossCard, SoftGoldLine, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(880f, 1.5f));
            AddIcon(bossCard, "BossIntroStarL", starDiamond, new Vector2(22f, 22f), new Vector2(-210f, 16f), ChampagneGold);
            AddIcon(bossCard, "BossIntroStarR", starDiamond, new Vector2(22f, 22f), new Vector2(210f, 16f), ChampagneGold);
            dlgView.bossCardRoot = bossCard.gameObject;
            dlgView.bossCardTitleText = CreateText("BossCardTitle", bossCard, font, 48, TextAnchor.MiddleCenter, ChampagneGold,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(760f, 60f), shadow: true);
            dlgView.bossCardTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.bossCardSubText = CreateText("BossCardSub", bossCard, font, 21, TextAnchor.MiddleCenter, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(760f, 32f), shadow: true);
            dlgView.bossCardSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bossCard.gameObject.SetActive(false);

            // Top-Left Borderless Genshin Quest Tracker (under circular Menu button)
            var tutCard = CreateImageRect("TutorialObjectiveCard", dlgRt, gradLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(16f, -106f), new Vector2(486f, 102f), sliced: false);
            tutCard.pivot = new Vector2(0f, 1f);
            CreateSolidRect("AccentBar", tutCard, ChampagneGold, new Vector2(0f, 0.5f), new Vector2(1.5f, 0f), new Vector2(3f, 88f));
            AddIcon(tutCard, "QuestStar", starDiamond, new Vector2(20f, 20f), new Vector2(-218f, 24f), ChampagneGold);
            dlgView.tutorialCardRoot = tutCard.gameObject;
            dlgView.tutorialTitleText = CreateText("TutTitle", tutCard, font, 19, TextAnchor.MiddleLeft, ChampagneGold,
                new Vector2(0f, 1f), new Vector2(44f, -15f), new Vector2(422f, 26f), shadow: true);
            dlgView.tutorialTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            dlgView.tutorialBodyText = CreateText("TutBody", tutCard, font, 16, TextAnchor.UpperLeft, IvoryText,
                new Vector2(0f, 1f), new Vector2(44f, -49f), new Vector2(422f, 44f), shadow: true);
            dlgView.tutorialBodyText.rectTransform.pivot = new Vector2(0f, 1f);
            dlgView.tutorialBodyText.lineSpacing = 1.24f;
            tutCard.gameObject.SetActive(false);

            // Full-screen invisible click-catcher for mandatory blocking tutorials
            var tutClickRt = CreateRect("TutorialClickCatcher", dlgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tutClickImg = tutClickRt.gameObject.AddComponent<Image>();
            tutClickImg.color = new Color(0f, 0f, 0f, 0.04f);
            tutClickImg.raycastTarget = true;
            var tutClickBtn = tutClickRt.gameObject.AddComponent<Button>();
            tutClickBtn.transition = Selectable.Transition.None;
            tutClickRt.gameObject.SetActive(false);
            dlgView.tutorialClickCatcherButton = tutClickBtn;

            // Borderless Full-Width Bottom Genshin/HSR Dialogue Scrim (NO heavy box!)
            var dlgScrim = CreateImageRect("RpgDialogueBanner", canvasGo.transform, gradBottom, Color.white,
                new Vector2(0f, 0f), Vector2.zero, new Vector2(0f, 232f), sliced: false);
            dlgScrim.anchorMin = new Vector2(0f, 0f);
            dlgScrim.anchorMax = new Vector2(1f, 0f);
            dlgScrim.pivot = new Vector2(0.5f, 0f);
            dlgScrim.anchoredPosition = Vector2.zero;
            dlgScrim.sizeDelta = new Vector2(0f, 232f);
            // Place cleanly above HUD & below menus/click-catcher? Keep DialogueImmersionLayer as parent? No — canvas full width ensures zero side gaps on wide screens!
            dlgView.dialogueRoot = dlgScrim.gameObject;

            var dlgContent = CreateRect("DialogueContent", dlgScrim, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1060f, 152f));
            dlgContent.pivot = new Vector2(0.5f, 0f);

            var spkFrame = CreateRect("SpeakerFrameRoot", dlgContent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(52f, 10f), new Vector2(96f, 96f));
            spkFrame.pivot = new Vector2(0.5f, 0.5f);
            dlgView.speakerFrameRoot = spkFrame.gameObject;
            var dlgPort = CreateMaskedPortrait(spkFrame, circleFill, luoPort, 86f);
            dlgView.speakerPortraitImg = dlgPort;
            var spkRing = CreateImageRect("SpeakerRing", spkFrame, ringSpr, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f), sliced: false);
            spkRing.pivot = new Vector2(0.5f, 0.5f);

            var textBlock = CreateRect("DialogueTextBlock", dlgContent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            textBlock.offsetMin = new Vector2(120f, 10f);
            textBlock.offsetMax = new Vector2(0f, -10f);
            dlgView.dialogueTextBlockRect = textBlock;

            dlgView.speakerNameText = CreateText("SpeakerName", textBlock, font, 24, TextAnchor.MiddleLeft, ChampagneGold,
                new Vector2(0f, 1f), new Vector2(0f, -6f), new Vector2(680f, 30f), shadow: true);
            dlgView.speakerNameText.rectTransform.pivot = new Vector2(0f, 1f);

            var dlgRule = CreateSolidRect("SpeakerRule", textBlock, SoftGoldLine, new Vector2(0f, 1f), new Vector2(0f, -42f), new Vector2(940f, 1.5f));
            dlgRule.anchorMin = new Vector2(0f, 1f);
            dlgRule.anchorMax = new Vector2(1f, 1f);
            dlgRule.pivot = new Vector2(0.5f, 1f);
            dlgRule.sizeDelta = new Vector2(0f, 1.5f);

            dlgView.dialogueBodyText = CreateText("DialogueBody", textBlock, font, 22, TextAnchor.UpperLeft, IvoryText,
                new Vector2(0f, 1f), new Vector2(0f, -54f), new Vector2(940f, 66f), shadow: true);
            var dlgBodyRt = dlgView.dialogueBodyText.rectTransform;
            dlgBodyRt.anchorMin = new Vector2(0f, 1f);
            dlgBodyRt.anchorMax = new Vector2(1f, 1f);
            dlgBodyRt.pivot = new Vector2(0.5f, 1f);
            dlgBodyRt.sizeDelta = new Vector2(0f, 66f);
            dlgView.dialogueBodyText.lineSpacing = 1.28f;

            var dlgStar = AddIcon(dlgContent, "ContinueStar", starDiamond, new Vector2(16f, 16f), new Vector2(360f, -58f), ChampagneGold);
            dlgView.dialogueContinueStar = dlgStar;
            dlgView.dialogueSkipText = CreateText("DialogueSkip", dlgContent, font, 16, TextAnchor.MiddleRight, new Color(0.90f, 0.84f, 0.66f, 0.94f),
                new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(204f, 22f), shadow: true);
            dlgView.dialogueSkipText.rectTransform.pivot = new Vector2(1f, 0f);
            dlgScrim.gameObject.SetActive(false);

            // Legacy Parry prompt kept minimal & clean (unused currently)
            var parryCard = CreateImageRect("InteractiveParryPrompt", dlgRt, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(680f, 108f), sliced: true);
            parryCard.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptRoot = parryCard.gameObject;
            dlgView.parryPromptTitleText = CreateText("ParryPromptTitle", parryCard, font, 28, TextAnchor.MiddleCenter, ChampagneGold,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(620f, 36f), shadow: true);
            dlgView.parryPromptTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptBodyText = CreateText("ParryPromptBody", parryCard, font, 19, TextAnchor.MiddleCenter, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(620f, 34f), shadow: true);
            dlgView.parryPromptBodyText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            parryCard.gameObject.SetActive(false);

            // Full-screen fade-to-black doorway transition overlay
            var fadeRt = CreateRect("ScreenFadeOverlay", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fadeRt.SetAsLastSibling();
            var fadeImg = fadeRt.gameObject.AddComponent<Image>();
            fadeImg.color = new Color(0f, 0f, 0f, 0f);
            fadeImg.raycastTarget = false;
            fadeRt.gameObject.SetActive(false);
            dlgView.screenFadeOverlay = fadeImg;

            // =========================================================================
            // 3. MOBILE TOUCH CONTROLS (Minimalist Genshin/HSR Glass Rings)
            // =========================================================================
            var touchRoot = CreateRect("TouchControlsLayer", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var joyZone = CreateRect("FloatingJoystickZone", touchRoot, Vector2.zero, new Vector2(0.44f, 0.78f), Vector2.zero, Vector2.zero);
            var joyZoneImg = joyZone.gameObject.AddComponent<Image>();
            joyZoneImg.color = new Color(0f, 0f, 0f, 0.01f);
            joyZoneImg.raycastTarget = true;

            var joyBase = CreateRect("JoyBase", touchRoot, Vector2.zero, Vector2.zero, new Vector2(210f, 185f), new Vector2(180f, 180f));
            joyBase.pivot = new Vector2(0.5f, 0.5f);
            var joyBaseImg = joyBase.gameObject.AddComponent<Image>();
            joyBaseImg.sprite = circleRing;
            joyBaseImg.color = new Color(1f, 1f, 1f, 0.62f);
            joyBaseImg.raycastTarget = false;

            var joyKnob = CreateRect("JoyKnob", joyBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
            joyKnob.pivot = new Vector2(0.5f, 0.5f);
            var joyKnobImg = joyKnob.gameObject.AddComponent<Image>();
            joyKnobImg.sprite = circleFill;
            joyKnobImg.color = new Color(0.95f, 0.89f, 0.74f, 0.84f);
            joyKnobImg.raycastTarget = false;

            var touchCtrl = joyZone.gameObject.AddComponent<TouchControlsView>();
            touchCtrl.touchLayerRoot = touchRoot.gameObject;
            touchCtrl.joystickZoneRect = joyZone;
            touchCtrl.joyBaseRect = joyBase;
            touchCtrl.joyKnobRect = joyKnob;
            touchCtrl.luoPortrait = luoPort;
            touchCtrl.xiaPortrait = xiaPort;
            hud.touchControlsRef = touchCtrl;

            Color glassDark = new Color(0.08f, 0.11f, 0.18f, 0.80f);
            touchCtrl.attackPad = CreateTouchPad("Pad_Attack", touchRoot, circleRing, iconAttack, font, "攻击",
                new Vector2(-128f, 128f), 160f, new Color(1f, 1f, 1f, 0.94f), IvoryText, out _);
            var atkChargeRt = CreateRect("AttackChargeRing", touchCtrl.attackPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 180f));
            atkChargeRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.attackChargeRing = atkChargeRt.gameObject.AddComponent<Image>();
            touchCtrl.attackChargeRing.sprite = ringSpr;
            touchCtrl.attackChargeRing.color = ChampagneGold;
            touchCtrl.attackChargeRing.type = Image.Type.Filled;
            touchCtrl.attackChargeRing.fillMethod = Image.FillMethod.Radial360;
            touchCtrl.attackChargeRing.raycastTarget = false;
            touchCtrl.attackChargeRing.enabled = false;

            touchCtrl.jumpPad = CreateTouchPad("Pad_Jump", touchRoot, circleRing, iconJump, font, "跳跃",
                new Vector2(-304f, 106f), 124f, glassDark, IvoryText, out _);
            touchCtrl.dashPad = CreateTouchPad("Pad_Dash", touchRoot, circleRing, iconDodge, font, "闪避",
                new Vector2(-288f, 254f), 122f, glassDark, AstralCyan, out _);
            touchCtrl.swapPad = CreateTouchPad("Pad_Swap", touchRoot, circleRing, iconSwap, font, "换人",
                new Vector2(-114f, 298f), 126f, glassDark, ChampagneGold, out touchCtrl.swapLabelText);
            var swapRingRt = CreateRect("SwapHighlightRing", touchCtrl.swapPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(146f, 146f));
            swapRingRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.swapHighlightRing = swapRingRt.gameObject.AddComponent<Image>();
            touchCtrl.swapHighlightRing.sprite = ringSpr;
            touchCtrl.swapHighlightRing.color = ChampagneGold;
            touchCtrl.swapHighlightRing.raycastTarget = false;
            touchCtrl.swapHighlightRing.enabled = false;

            touchCtrl.weaponPad = CreateTouchPad("Pad_Weapon", touchRoot, circleRing, iconAttack, font, "WPN",
                new Vector2(-438f, 198f), 112f, glassDark, IvoryText, out _);
            touchCtrl.ultPad = CreateTouchPad("Pad_Ult", touchRoot, circleRing, starDiamond, font, "ULT",
                new Vector2(-258f, 396f), 118f, glassDark, ChampagneGold, out touchCtrl.ultLabelText);
            var ultRingRt = CreateRect("UltReadyRing", touchCtrl.ultPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(138f, 138f));
            ultRingRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.ultReadyRing = ultRingRt.gameObject.AddComponent<Image>();
            touchCtrl.ultReadyRing.sprite = ringSpr;
            touchCtrl.ultReadyRing.color = ChampagneGold;
            touchCtrl.ultReadyRing.raycastTarget = false;
            touchCtrl.ultReadyRing.enabled = false;
            touchCtrl.weaponPad.gameObject.SetActive(false);
            touchCtrl.ultPad.gameObject.SetActive(false);

            touchCtrl.potionPad = CreateTouchPad("Pad_Potion", touchRoot, circleRing, iconPotion, font, "喝药",
                new Vector2(-426f, 186f), 118f, new Color(0.14f, 0.24f, 0.22f, 0.88f), Color.white, out touchCtrl.potionLabelText);
            touchCtrl.potionPad.gameObject.SetActive(false);

            // =========================================================================
            // 4. OPENING CUTSCENE, TITLE, PAUSE DRAWER, SETTINGS, SAVES, DEFEAT, VICTORY
            // =========================================================================
            var flow = canvasGo.AddComponent<GameFlowUiController>();
            flow.hudRoot = hudGo.gameObject;
            flow.touchControls = touchCtrl;
            flow.luoPortrait = luoPort;
            flow.luoRagePortrait = luoRagePort;
            flow.xiaPortrait = xiaPort;

            // Keep OpeningCutscene above HUD & dialogue scrim
            flow.openingCutscene = BuildOpeningCutsceneOverlay(canvasGo.transform, font,
                btnSlate, gradLeft, gradBottom, circleFill, ringSpr, starDiamond,
                luoPort, xiaPort, tricksterPort, guardPort);

            // --- 4A. Title Screen (Atmospheric Genshin/HSR open vista + Ivory primary capsule) ---
            var titlePnl = CreateModalBackdrop("TitleOverlay", canvasGo.transform, new Color(0.04f, 0.05f, 0.10f, 0.14f));
            flow.titlePanel = titlePnl.gameObject;
            var titleScrim = CreateImageRect("TitleBottomScrim", titlePnl, gradBottom, Color.white,
                Vector2.zero, Vector2.zero, new Vector2(0f, 420f), sliced: false);
            titleScrim.anchorMin = new Vector2(0f, 0f);
            titleScrim.anchorMax = new Vector2(1f, 0f);
            titleScrim.pivot = new Vector2(0.5f, 0f);
            titleScrim.anchoredPosition = Vector2.zero;
            titleScrim.sizeDelta = new Vector2(0f, 420f);

            var titleBand = CreateSolidRect("TitleTopSoftBand", titlePnl, new Color(0.05f, 0.07f, 0.13f, 0.42f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1080f, 132f));
            flow.titleMainText = CreateText("TitleMain", titleBand, font, 58, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(1460f, 80f), shadow: true);
            flow.titleMainText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            CreateSolidRect("TitleRuleL", titleBand, SoftGoldLine, new Vector2(0.5f, 0.5f), new Vector2(-190f, -34f), new Vector2(300f, 1.5f));
            CreateSolidRect("TitleRuleR", titleBand, SoftGoldLine, new Vector2(0.5f, 0.5f), new Vector2(190f, -34f), new Vector2(300f, 1.5f));
            AddIcon(titleBand, "TitleCenterStar", starDiamond, new Vector2(22f, 22f), new Vector2(0f, -34f), ChampagneGold);

            flow.titleSubText = CreateText("TitleSub", titlePnl, font, 24, TextAnchor.MiddleCenter, ChampagneGold,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 108f), new Vector2(900f, 38f), shadow: true);
            flow.titleSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.titleSubText.gameObject.SetActive(false);

            flow.startNewButton = CreatePillButton("BtnStartNew", titlePnl, btnIvory, font, "开始新游戏", 24, DarkInkText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -42f), new Vector2(340f, 62f), out flow.startNewBtnText);
            AddIcon(flow.startNewButton.transform, "BtnStarL", starDiamond, new Vector2(14f, 14f), new Vector2(-128f, 0f), new Color(0.76f, 0.62f, 0.32f, 0.92f));
            AddIcon(flow.startNewButton.transform, "BtnStarR", starDiamond, new Vector2(14f, 14f), new Vector2(128f, 0f), new Color(0.76f, 0.62f, 0.32f, 0.92f));

            flow.continueButton = CreatePillButton("BtnContinue", titlePnl, btnSlate, font, "继续闯关", 22, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -118f), new Vector2(340f, 54f), out flow.continueBtnText);

            // Bottom-right neat vertical utility pills
            flow.titleSettingsButton = CreatePillButton("BtnTitleSettings", titlePnl, btnSlate, font, "设置", 21, IvoryText,
                new Vector2(1f, 0f), new Vector2(-136f, 178f), new Vector2(176f, 48f), out flow.titleSettingsBtnText);
            flow.titleSaveButton = CreatePillButton("BtnTitleSaves", titlePnl, btnSlate, font, "存档", 21, IvoryText,
                new Vector2(1f, 0f), new Vector2(-136f, 118f), new Vector2(176f, 48f), out flow.titleSaveBtnText);
            flow.titleQuitButton = CreatePillButton("BtnTitleQuit", titlePnl, btnSlate, font, "退出游戏", 21, CoralDangerText,
                new Vector2(1f, 0f), new Vector2(-136f, 58f), new Vector2(176f, 48f), out flow.titleQuitBtnText);

            // --- 4B. Pause Menu (Signature Genshin/HSR Left-Docked Frosted Drawer) ---
            var pausePnl = CreateModalBackdrop("PauseOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.56f));
            flow.pausePanel = pausePnl.gameObject;

            var drawer = CreateSolidRect("PauseLeftDrawer", pausePnl, new Color(0.07f, 0.09f, 0.15f, 0.96f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(440f, 0f));
            drawer.anchorMin = new Vector2(0f, 0f);
            drawer.anchorMax = new Vector2(0f, 1f);
            drawer.pivot = new Vector2(0f, 0.5f);
            drawer.anchoredPosition = Vector2.zero;
            drawer.sizeDelta = new Vector2(440f, 0f);
            var drawerEdge = CreateSolidRect("DrawerGoldEdge", drawer, ChampagneGold, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            drawerEdge.anchorMin = new Vector2(1f, 0f);
            drawerEdge.anchorMax = new Vector2(1f, 1f);
            drawerEdge.sizeDelta = new Vector2(2f, 0f);

            // Drawer profile header
            var pPortWrap = CreateRect("PausePortraitWrap", drawer, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -104f), new Vector2(82f, 82f));
            pPortWrap.pivot = new Vector2(0.5f, 0.5f);
            flow.pauseHeroPortraitImg = CreateMaskedPortrait(pPortWrap, circleFill, xiaPort, 74f);
            CreateImageRect("PausePortRing", pPortWrap, ringSpr, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f), sliced: false).pivot = new Vector2(0.5f, 0.5f);

            flow.pauseHeroNameText = CreateText("PauseHeroName", drawer, font, 28, TextAnchor.MiddleLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(142f, -74f), new Vector2(260f, 36f), shadow: false);
            flow.pauseHeroNameText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.pauseLocationText = CreateText("PauseLocation", drawer, font, 17, TextAnchor.MiddleLeft, ChampagneGold,
                new Vector2(0f, 1f), new Vector2(142f, -114f), new Vector2(260f, 26f), shadow: false);
            flow.pauseLocationText.rectTransform.pivot = new Vector2(0f, 1f);

            CreateSolidRect("DrawerHeaderRule", drawer, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(364f, 1.5f));
            flow.pauseTitleText = CreateText("PauseTitle", drawer, font, 18, TextAnchor.MiddleLeft, MutedLightText,
                new Vector2(0f, 1f), new Vector2(40f, -190f), new Vector2(260f, 26f), shadow: false);
            flow.pauseTitleText.rectTransform.pivot = new Vector2(0f, 1f);

            flow.resumeButton = CreatePillButton("BtnResume", drawer, btnIvory, font, "继续游戏", 23, DarkInkText,
                new Vector2(0.5f, 1f), new Vector2(0f, -264f), new Vector2(356f, 56f), out flow.resumeBtnText);
            flow.pauseSaveButton = CreatePillButton("BtnPauseSaves", drawer, btnSlate, font, "存档", 22, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(356f, 54f), out flow.pauseSaveBtnText);
            flow.pauseSettingsButton = CreatePillButton("BtnPauseSettings", drawer, btnSlate, font, "设置", 22, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -412f), new Vector2(356f, 54f), out flow.pauseSettingsBtnText);
            flow.pauseRestartButton = CreatePillButton("BtnPauseRestart", drawer, btnSlate, font, "重玩第一章", 22, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -484f), new Vector2(356f, 54f), out flow.pauseRestartBtnText);

            flow.pauseQuitButton = CreatePillButton("BtnPauseQuit", drawer, btnSlate, font, "退出游戏", 21, CoralDangerText,
                new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(356f, 52f), out flow.pauseQuitBtnText);
            pausePnl.gameObject.SetActive(false);

            // --- 4C. Settings Modal (HSR/Genshin Glass Window) ---
            var setBackdrop = CreateModalBackdrop("SettingsOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.68f));
            flow.settingsPanel = setBackdrop.gameObject;
            var setBox = CreateImageRect("SettingsBox", setBackdrop, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 540f), sliced: true);
            setBox.pivot = new Vector2(0.5f, 0.5f);

            AddIcon(setBox, "SettingsStar", starDiamond, new Vector2(22f, 22f), new Vector2(-362f, 226f), ChampagneGold);
            flow.settingsTitleText = CreateText("SettingsTitle", setBox, font, 32, TextAnchor.MiddleLeft, IvoryText,
                new Vector2(0f, 1f), new Vector2(68f, -24f), new Vector2(460f, 44f), shadow: false);
            flow.settingsTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.settingsCloseButton = CreateCloseButton("BtnSettingsClose", setBox, circleRing, iconClose, new Vector2(-42f, -44f));
            CreateSolidRect("SettingsRule", setBox, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(736f, 1.5f));

            // 4 Settings Cards
            flow.bgmVolButton = CreateSettingRow("RowBgm", setBox, panelCard, barTrack, barFill, btnIvory, font,
                "背景音乐", "100%", 116f, hasBar: true, out flow.bgmVolFillImg, out flow.bgmVolBtnText);
            flow.sfxVolButton = CreateSettingRow("RowSfx", setBox, panelCard, barTrack, barFill, btnIvory, font,
                "游戏音效", "100%", 26f, hasBar: true, out flow.sfxVolFillImg, out flow.sfxVolBtnText);
            flow.displayModeButton = CreateSettingRow("RowDisplay", setBox, panelCard, barTrack, barFill, btnIvory, font,
                "显示模式", "窗口", -64f, hasBar: false, out _, out flow.displayModeBtnText);
            flow.settingsTouchButton = CreateSettingRow("RowTouch", setBox, panelCard, barTrack, barFill, btnIvory, font,
                "触屏按键", "关闭", -154f, hasBar: false, out _, out flow.settingsTouchBtnText);

            flow.settingsBackButton = CreatePillButton("BtnSettingsBack", setBox, btnSlate, font, "返回", 21, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(220f, 48f), out flow.settingsBackBtnText);
            setBackdrop.gameObject.SetActive(false);

            // --- 4D. 3-Slot Save/Load Modal (HSR/Genshin Archive Cards) ---
            var savBackdrop = CreateModalBackdrop("SaveSlotsOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.68f));
            flow.saveSlotsPanel = savBackdrop.gameObject;
            var savBox = CreateImageRect("SaveSlotsBox", savBackdrop, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 560f), sliced: true);
            savBox.pivot = new Vector2(0.5f, 0.5f);

            AddIcon(savBox, "SavesStar", starDiamond, new Vector2(22f, 22f), new Vector2(-442f, 236f), ChampagneGold);
            flow.saveSlotsTitleText = CreateText("SaveSlotsTitle", savBox, font, 32, TextAnchor.MiddleLeft, IvoryText,
                new Vector2(0f, 1f), new Vector2(68f, -24f), new Vector2(560f, 44f), shadow: false);
            flow.saveSlotsTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.saveSlotsCloseButton = CreateCloseButton("BtnSavesClose", savBox, circleRing, iconClose, new Vector2(-42f, -44f));
            CreateSolidRect("SavesRule", savBox, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(896f, 1.5f));

            flow.slotSummaryTexts = new Text[3];
            flow.slotSaveButtons = new Button[3];
            flow.slotSaveBtnTexts = new Text[3];
            flow.slotLoadButtons = new Button[3];
            flow.slotLoadBtnTexts = new Text[3];
            flow.slotDelButtons = new Button[3];
            flow.slotDelBtnTexts = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                float rowY = 112f - i * 114f;
                var row = CreateImageRect($"SlotRow_{i}", savBox, panelCard, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0f, rowY), new Vector2(896f, 96f), sliced: true);
                row.pivot = new Vector2(0.5f, 0.5f);

                var badge = CreateImageRect("IndexBadge", row, circleRing, ChampagneGold,
                    new Vector2(0f, 0.5f), new Vector2(52f, 0f), new Vector2(56f, 56f), sliced: false);
                badge.pivot = new Vector2(0.5f, 0.5f);
                var bTxt = CreateText("IdxNum", badge, font, 22, TextAnchor.MiddleCenter, ChampagneGold,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 40f), shadow: false);
                bTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                bTxt.text = $"0{i + 1}";

                var sumTxt = CreateText($"SlotSummary_{i}", row, font, 20, TextAnchor.MiddleLeft, IvoryText,
                    new Vector2(0f, 0.5f), new Vector2(98f, 0f), new Vector2(440f, 68f), shadow: false);
                sumTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
                sumTxt.lineSpacing = 1.28f;
                flow.slotSummaryTexts[i] = sumTxt;

                flow.slotSaveButtons[i] = CreatePillButton($"BtnSlotSave_{i}", row, btnIvory, font, "保存", 19, DarkInkText,
                    new Vector2(1f, 0.5f), new Vector2(-286f, 0f), new Vector2(102f, 44f), out flow.slotSaveBtnTexts[i]);
                flow.slotLoadButtons[i] = CreatePillButton($"BtnSlotLoad_{i}", row, btnSlate, font, "读取", 19, AstralCyan,
                    new Vector2(1f, 0.5f), new Vector2(-174f, 0f), new Vector2(102f, 44f), out flow.slotLoadBtnTexts[i]);
                flow.slotDelButtons[i] = CreatePillButton($"BtnSlotDel_{i}", row, btnSlate, font, "删除", 19, CoralDangerText,
                    new Vector2(1f, 0.5f), new Vector2(-66f, 0f), new Vector2(94f, 44f), out flow.slotDelBtnTexts[i]);
            }

            flow.saveSlotsBackButton = CreatePillButton("BtnSaveSlotsBack", savBox, btnSlate, font, "返回", 21, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(220f, 48f), out flow.saveSlotsBackBtnText);
            savBackdrop.gameObject.SetActive(false);

            // --- 4E. Defeat Overlay (HSR full-width center band) ---
            var defeatPnl = CreateModalBackdrop("DefeatOverlay", canvasGo.transform, new Color(0.06f, 0.03f, 0.05f, 0.70f));
            flow.defeatPanel = defeatPnl.gameObject;
            var dBand = CreateSolidRect("DefeatBand", defeatPnl, new Color(0.10f, 0.04f, 0.06f, 0.88f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 340f));
            dBand.anchorMin = new Vector2(0f, 0.5f);
            dBand.anchorMax = new Vector2(1f, 0.5f);
            dBand.sizeDelta = new Vector2(0f, 340f);
            CreateSolidRect("DefLineTop", dBand, new Color(0.92f, 0.42f, 0.38f, 0.7f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(760f, 1.5f));
            CreateSolidRect("DefLineBot", dBand, new Color(0.92f, 0.42f, 0.38f, 0.7f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(760f, 1.5f));
            flow.defeatTitleText = CreateText("DefeatTitle", dBand, font, 52, TextAnchor.MiddleCenter, CoralDangerText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 78f), new Vector2(820f, 68f), shadow: true);
            flow.defeatTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.respawnBellButton = CreatePillButton("BtnRespawnBell", dBand, btnIvory, font, "重战当前小关", 22, DarkInkText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(340f, 56f), out flow.respawnBellBtnText);
            flow.defeatRestartButton = CreatePillButton("BtnDefeatRestart", dBand, btnSlate, font, "重玩第一章", 21, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(340f, 50f), out flow.defeatRestartBtnText);
            defeatPnl.gameObject.SetActive(false);

            // --- 4F. Victory Overlay (HSR full-width center band) ---
            var vicPnl = CreateModalBackdrop("VictoryOverlay", canvasGo.transform, new Color(0.03f, 0.05f, 0.10f, 0.72f));
            flow.victoryPanel = vicPnl.gameObject;
            var vBand = CreateSolidRect("VictoryBand", vicPnl, new Color(0.07f, 0.10f, 0.17f, 0.90f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 400f));
            vBand.anchorMin = new Vector2(0f, 0.5f);
            vBand.anchorMax = new Vector2(1f, 0.5f);
            vBand.sizeDelta = new Vector2(0f, 400f);
            CreateSolidRect("VicLineTop", vBand, ChampagneGold, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(880f, 2f));
            CreateSolidRect("VicLineBot", vBand, ChampagneGold, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(880f, 2f));
            AddIcon(vBand, "VicStar", starDiamond, new Vector2(28f, 28f), new Vector2(0f, 152f), ChampagneGold);
            flow.victoryTitleText = CreateText("VictoryTitle", vBand, font, 50, TextAnchor.MiddleCenter, ChampagneGold,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(1140f, 70f), shadow: true);
            flow.victoryTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryDescText = CreateText("VictoryDesc", vBand, font, 24, TextAnchor.MiddleCenter, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(1020f, 96f), shadow: false);
            flow.victoryDescText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryDescText.lineSpacing = 1.32f;
            flow.victoryReplayButton = CreatePillButton("BtnVictoryReplay", vBand, btnIvory, font, "重玩第一章", 23, DarkInkText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -112f), new Vector2(340f, 58f), out flow.victoryReplayBtnText);
            vicPnl.gameObject.SetActive(false);

            var verifier = systemsGo.AddComponent<AutoSmokeVerifier>();
            verifier.flowUi = flow;
            verifier.touchView = touchCtrl;
        }

        private static OpeningCutsceneView BuildOpeningCutsceneOverlay(Transform canvasTransform, Font font,
            Sprite btnSlate, Sprite gradLeft, Sprite gradBottom, Sprite circleFill, Sprite ringSpr, Sprite starDiamond,
            Sprite luoPort, Sprite xiaPort, Sprite tricksterPort, Sprite guardPort)
        {
            var root = CreateRect("OpeningCutsceneOverlay", canvasTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.03f, 0.06f, 1f);
            bg.raycastTarget = true;

            var shakeRoot = CreateRect("PanelShakeRoot", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cgRt = CreateRect("CgImage", shakeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cgImg = cgRt.gameObject.AddComponent<Image>();
            cgImg.color = Color.white;
            cgImg.preserveAspect = true;
            cgImg.raycastTarget = false;

            var glitchARt = CreateRect("GlitchStripA", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 20f));
            glitchARt.pivot = new Vector2(0.5f, 0.5f);
            var glitchA = glitchARt.gameObject.AddComponent<Image>();
            glitchA.color = new Color(0.18f, 0.96f, 1f, 0.30f);
            glitchA.raycastTarget = false;
            glitchA.enabled = false;

            var glitchBRt = CreateRect("GlitchStripB", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 16f));
            glitchBRt.pivot = new Vector2(0.5f, 0.5f);
            var glitchB = glitchBRt.gameObject.AddComponent<Image>();
            glitchB.color = new Color(1f, 0.22f, 0.80f, 0.28f);
            glitchB.raycastTarget = false;
            glitchB.enabled = false;

            var flashRt = CreateRect("FlashOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var flashImg = flashRt.gameObject.AddComponent<Image>();
            flashImg.color = new Color(1f, 1f, 1f, 0f);
            flashImg.raycastTarget = false;
            flashImg.enabled = false;

            // Full-screen click-to-advance invisible button
            var advRt = CreateRect("AdvanceClickArea", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var advImg = advRt.gameObject.AddComponent<Image>();
            advImg.color = new Color(0f, 0f, 0f, 0f);
            advImg.raycastTarget = true;
            var advBtn = advRt.gameObject.AddComponent<Button>();
            advBtn.transition = Selectable.Transition.None;

            // Top-left sleek HSR act ribbon
            var actRibbon = CreateImageRect("ActBadge", root, gradLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, -28f), new Vector2(400f, 46f), sliced: false);
            actRibbon.pivot = new Vector2(0f, 1f);
            AddIcon(actRibbon, "ActStar", starDiamond, new Vector2(18f, 18f), new Vector2(-164f, 0f), ChampagneGold);
            var actTxt = CreateText("ActBadgeText", actRibbon, font, 21, TextAnchor.MiddleLeft, ChampagneGold,
                new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(320f, 34f), shadow: true);
            actTxt.rectTransform.pivot = new Vector2(0f, 0.5f);

            var progTxt = CreateText("PanelProgress", root, font, 18, TextAnchor.MiddleLeft, IvoryText,
                new Vector2(0f, 1f), new Vector2(416f, -34f), new Vector2(120f, 30f), shadow: true);
            progTxt.rectTransform.pivot = new Vector2(0f, 1f);
            progTxt.gameObject.SetActive(false);

            // Top-right frosted slate Skip pill
            var skipBtn = CreatePillButton("BtnSkipCutscene", root, btnSlate, font, "跳过剧情 >>", 19, IvoryText,
                new Vector2(1f, 1f), new Vector2(-116f, -52f), new Vector2(164f, 44f), out Text skipTxt);

            // Bottom full-width borderless Genshin/HSR cinema scrim
            var scrim = CreateImageRect("CutsceneDialogueBox", root, gradBottom, Color.white,
                Vector2.zero, Vector2.zero, new Vector2(0f, 268f), sliced: false);
            scrim.anchorMin = new Vector2(0f, 0f);
            scrim.anchorMax = new Vector2(1f, 0f);
            scrim.pivot = new Vector2(0.5f, 0f);
            scrim.anchoredPosition = Vector2.zero;
            scrim.sizeDelta = new Vector2(0f, 268f);

            var content = CreateRect("CutsceneContent", scrim, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1180f, 146f));
            content.pivot = new Vector2(0.5f, 0f);

            var spkFrame = CreateRect("SpeakerFrameRoot", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -60f), new Vector2(108f, 108f));
            spkFrame.pivot = new Vector2(0.5f, 0.5f);
            var spkImg = CreateMaskedPortrait(spkFrame, circleFill, luoPort, 98f);
            CreateImageRect("SpeakerRing", spkFrame, ringSpr, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(108f, 108f), sliced: false).pivot = new Vector2(0.5f, 0.5f);

            var spkName = CreateText("SpeakerName", content, font, 27, TextAnchor.MiddleLeft, ChampagneGold,
                new Vector2(0f, 1f), new Vector2(140f, 0f), new Vector2(900f, 34f), shadow: true);
            spkName.rectTransform.pivot = new Vector2(0f, 1f);

            var rule = CreateSolidRect("CutRule", content, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(1180f, 1.5f));
            rule.pivot = new Vector2(0.5f, 1f);

            var bodyTxt = CreateText("CutsceneBody", content, font, 25, TextAnchor.UpperLeft, IvoryText,
                new Vector2(0f, 1f), new Vector2(140f, -48f), new Vector2(1040f, 84f), shadow: true);
            bodyTxt.rectTransform.pivot = new Vector2(0f, 1f);
            bodyTxt.lineSpacing = 1.32f;

            var cStar = AddIcon(content, "ContinueStar", starDiamond, new Vector2(16f, 16f), new Vector2(448f, -60f), ChampagneGold);
            var nextTxt = CreateText("ContinuePrompt", content, font, 17, TextAnchor.MiddleRight, new Color(0.92f, 0.85f, 0.65f, 0.94f),
                new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(204f, 24f), shadow: true);
            nextTxt.rectTransform.pivot = new Vector2(1f, 0f);

            var view = root.gameObject.AddComponent<OpeningCutsceneView>();
            view.overlayRoot = root.gameObject;
            view.panelShakeRoot = shakeRoot;
            view.cgImage = cgImg;
            view.flashOverlay = flashImg;
            view.glitchStripA = glitchA;
            view.glitchStripB = glitchB;
            view.actBadgeText = actTxt;
            view.panelProgressText = progTxt;
            view.advanceButton = advBtn;
            view.skipButton = skipBtn;
            view.skipButtonText = skipTxt;
            view.dialoguePanel = scrim.gameObject;
            view.speakerFrameRoot = spkFrame.gameObject;
            view.speakerPortraitImg = spkImg;
            view.speakerNameText = spkName;
            view.bodyText = bodyTxt;
            view.continuePromptText = nextTxt;
            view.continueStarGraphic = cStar;
            view.luoPortrait = luoPort;
            view.xiaPortrait = xiaPort;
            view.tricksterPortrait = tricksterPort;
            view.guardPortrait = guardPort;
            view.cgPanels = new[]
            {
                Load("Assets/_Game/Art/Cutscenes/cg_01_bus_isekai.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_02_loop_deaths.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_03_return_home.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_04_genshin_home.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_05_transform_glitch.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_06_hegang_gate.png")
            };

            root.gameObject.SetActive(false);
            return view;
        }

        // =========================================================================
        // Helper builders (zero outline bloat, crisp shadows & 9-slice fidelity)
        // =========================================================================
        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static RectTransform CreateSolidRect(string name, Transform parent, Color color,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform CreateImageRect(string name, Transform parent, Sprite sprite, Color color,
            Vector2 anchor, Vector2 pos, Vector2 size, bool sliced)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = anchor;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = (sprite != null && sliced) ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform CreateModalBackdrop(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return rt;
        }

        private static Text CreateText(string name, Transform parent, Font font, int fontSize, TextAnchor align,
            Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool shadow)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = anchor;
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            if (shadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = SoftShadowColor;
                sh.effectDistance = new Vector2(0f, -2f);
            }
            return txt;
        }

        private static Image AddIcon(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 pos, Color tint)
        {
            var rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateMaskedPortrait(RectTransform parent, Sprite maskCircle, Sprite portrait, float innerSize)
        {
            var maskRt = CreateRect("PortraitMask", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(innerSize, innerSize));
            maskRt.pivot = new Vector2(0.5f, 0.5f);
            var maskImg = maskRt.gameObject.AddComponent<Image>();
            maskImg.sprite = maskCircle;
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            var mask = maskRt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var bgRt = CreateSolidRect("PortBg", maskRt, new Color(0.08f, 0.11f, 0.18f, 0.96f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(innerSize, innerSize));
            bgRt.SetAsFirstSibling();

            var imgRt = CreateRect("Img", maskRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(innerSize, innerSize));
            imgRt.pivot = new Vector2(0.5f, 0.5f);
            var img = imgRt.gameObject.AddComponent<Image>();
            img.sprite = portrait;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateFillBar(string name, RectTransform track, Sprite barFill, Color color, float w, float h)
        {
            float inset = Mathf.Max(2f, (track.sizeDelta.x - w) * 0.5f);
            var rt = CreateRect(name, track, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(inset, 0f), new Vector2(w, h));
            rt.pivot = new Vector2(0f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = barFill;
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            return img;
        }

        private static RectTransform CreateKeycap(Transform parent, Sprite keycapSpr, Font font, string keyLabel,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = CreateImageRect($"Key_{keyLabel}", parent, keycapSpr, Color.white, anchor, pos, size, sliced: true);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var txt = CreateText("Lbl", rt, font, 12, TextAnchor.MiddleCenter, IvoryText,
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(6f, 2f), shadow: false);
            txt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            txt.text = keyLabel;
            return rt;
        }

        private static Button CreatePillButton(string name, Transform parent, Sprite pillSpr, Font font, string label,
            int fontSize, Color textColor, Vector2 anchor, Vector2 pos, Vector2 size, out Text labelOut)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = pillSpr;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.04f, 0.98f, 1f);
            colors.pressedColor = new Color(0.84f, 0.82f, 0.78f, 1f);
            colors.disabledColor = new Color(0.55f, 0.58f, 0.64f, 0.55f);
            btn.colors = colors;

            labelOut = CreateText("Label", rt, font, fontSize, TextAnchor.MiddleCenter, textColor,
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(20f, 6f), shadow: false);
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            return btn;
        }

        private static Button CreateCloseButton(string name, Transform parent, Sprite ringSpr, Sprite closeIcon, Vector2 topRightOffset)
        {
            var rt = CreateRect(name, parent, new Vector2(1f, 1f), new Vector2(1f, 1f), topRightOffset, new Vector2(40f, 40f));
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ringSpr;
            img.color = Color.white;
            img.raycastTarget = true;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            AddIcon(rt, "XIcon", closeIcon, new Vector2(18f, 18f), Vector2.zero, IvoryText);
            return btn;
        }

        private static Button CreateSettingRow(string name, Transform parent, Sprite cardSpr, Sprite trackSpr, Sprite fillSpr,
            Sprite pillSpr, Font font, string leftLabel, string initialValue, float rowY, bool hasBar,
            out Image barFillOut, out Text pillTextOut)
        {
            var row = CreateImageRect(name, parent, cardSpr, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, rowY), new Vector2(736f, 72f), sliced: true);
            row.pivot = new Vector2(0.5f, 0.5f);

            var lbl = CreateText("RowLabel", row, font, 22, TextAnchor.MiddleLeft, IvoryText,
                new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(190f, 40f), shadow: false);
            lbl.rectTransform.pivot = new Vector2(0f, 0.5f);
            lbl.text = leftLabel;

            barFillOut = null;
            if (hasBar)
            {
                var track = CreateImageRect("VolTrack", row, trackSpr, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(276f, 12f), sliced: true);
                track.pivot = new Vector2(0.5f, 0.5f);
                barFillOut = CreateFillBar("VolFill", track, fillSpr, ChampagneGold, 268f, 6f);
            }

            return CreatePillButton($"Btn_{name}", row, pillSpr, font, initialValue, 20, DarkInkText,
                new Vector2(1f, 0.5f), new Vector2(-106f, 0f), new Vector2(160f, 44f), out pillTextOut);
        }

        private static ActionPadButton CreateTouchPad(string name, Transform parent, Sprite ringSpr, Sprite iconSpr, Font font,
            string label, Vector2 anchoredFromBottomRight, float diameterPx, Color baseTint, Color iconTint, out Text labelOut)
        {
            var rt = CreateRect(name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                anchoredFromBottomRight, new Vector2(diameterPx, diameterPx));
            rt.pivot = new Vector2(0.5f, 0.5f);

            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ringSpr;
            img.color = baseTint;
            img.raycastTarget = true;

            var pad = rt.gameObject.AddComponent<ActionPadButton>();
            pad.backgroundImg = img;
            pad.idleColor = baseTint;
            pad.pressedColor = new Color(0.94f, 0.85f, 0.58f, 0.96f);

            if (iconSpr != null)
            {
                float iconSize = diameterPx * 0.42f;
                var icRt = CreateRect("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, diameterPx * 0.09f), new Vector2(iconSize, iconSize));
                icRt.pivot = new Vector2(0.5f, 0.5f);
                var icImg = icRt.gameObject.AddComponent<Image>();
                icImg.sprite = iconSpr;
                icImg.preserveAspect = true;
                icImg.color = iconTint;
                icImg.raycastTarget = false;
            }

            labelOut = CreateText("Label", rt, font, Mathf.RoundToInt(Mathf.Clamp(diameterPx * 0.14f, 16f, 20f)),
                TextAnchor.MiddleCenter, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -diameterPx * 0.25f), new Vector2(diameterPx - 14f, 24f), shadow: true);
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            return pad;
        }
    }
}
