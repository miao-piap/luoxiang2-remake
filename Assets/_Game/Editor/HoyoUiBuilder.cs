using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;
using Luo2.UI;

namespace Luo2.Editor
{
    /// <summary>
    /// V23 Genshin Impact (原神) × Honkai: Star Rail (崩坏：星穹铁道) UI Builder with Stylized Typography:
    /// - Bespoke brush-calligraphy + fantasy-serif sculpted Title Logo graphic (`hoyo_title_logo.png`).
    /// - Paired stylized LXGWWenKai-Medium (display) & LXGWWenKai-Regular (body) fonts (0 missing glyphs).
    /// - Three reusable typography presets powered by zero-alloc `HoyoTextStyle` vertical vertex gradients:
    ///     * GoldDisplay: pearl-gold metallic gradient + dark-navy micro-outline + soft drop shadow.
    ///     * IvoryUi: luminous pearl-ivory gradient + soft drop shadow.
    ///     * EngravedPill: dark bronze-charcoal ink + warm ivory bottom letterpress highlight.
    /// </summary>
    internal static class HoyoUiBuilder
    {
        private const string HoyoDir = "Assets/_Game/Art/UI/Hoyo/";

        private static readonly Color AstralSlateBg = new Color(0.07f, 0.09f, 0.15f, 0.96f);
        private static readonly Color ChampagneGold = new Color(0.92f, 0.82f, 0.56f, 1f);
        private static readonly Color SoftGoldLine = new Color(0.90f, 0.81f, 0.58f, 0.56f);
        private static readonly Color IvoryText = new Color(0.97f, 0.96f, 0.92f, 1f);
        private static readonly Color DarkInkText = new Color(0.14f, 0.12f, 0.10f, 1f);
        private static readonly Color MutedLightText = new Color(0.76f, 0.80f, 0.88f, 0.92f);
        private static readonly Color CoralDangerText = new Color(0.96f, 0.60f, 0.56f, 1f);
        private static readonly Color EmeraldHp = new Color(0.52f, 0.88f, 0.32f, 1f);
        private static readonly Color AstralCyan = new Color(0.36f, 0.87f, 0.99f, 1f);
        private static readonly Color SoftShadowColor = new Color(0.02f, 0.03f, 0.08f, 0.90f);
        private static readonly Color GoldOutlineColor = new Color(0.04f, 0.06f, 0.12f, 0.80f);

        private static readonly Color GoldGradTop = new Color(1.00f, 0.98f, 0.88f, 1f);
        private static readonly Color GoldGradBot = new Color(0.87f, 0.71f, 0.38f, 1f);
        private static readonly Color IvoryGradTop = Color.white;
        private static readonly Color IvoryGradBot = new Color(0.90f, 0.87f, 0.80f, 1f);

        private static Sprite Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);

        public static void BuildAdaptiveCanvasUi(GameObject systemsGo, Font uiFont, Font displayFont,
            Sprite circleSpr, Sprite ringSpr, Sprite softGlowSpr, Material additiveVfxMat, HeroPartyDirector party)
        {
            // Character portraits & existing game icons
            Sprite luoPort = Load("Assets/_Game/Art/UI/portrait_luo.png");
            Sprite luoRagePort = Load("Assets/_Game/Art/UI/portrait_luo_rage.png");
            Sprite xiaPort = Load("Assets/_Game/Art/UI/portrait_xia.png");
            Sprite xiaWindPort = Load("Assets/_Game/Art/UI/portrait_xia_wind.png");
            Sprite zhuoPort = Load("Assets/_Game/Art/UI/portrait_zhuo.png");
            Sprite wuPort = Load("Assets/_Game/Art/UI/portrait_wushurui.png");
            Sprite tricksterPort = Load("Assets/_Game/Art/UI/portrait_trickster.png");
            Sprite guardPort = Load("Assets/_Game/Art/UI/portrait_guard.png");
            Sprite iconPotion = Load("Assets/_Game/Art/UI/icon_potion.png");
            Sprite iconSwap = Load("Assets/_Game/Art/UI/icon_swap.png");
            Sprite vignetteSpr = Load("Assets/_Game/Art/UI/ui_vignette.png");

            // HoYoverse UI Sprite Kit + Bespoke V23 Title Logo
            Sprite titleLogoSpr = Load(HoyoDir + "hoyo_title_logo.png");
            Sprite piaomiaoLogoSpr = Load(HoyoDir + "logo_piaomiao_splash.png");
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
            Sprite iconSkillLuo = Load(HoyoDir + "hoyo_icon_skill_luo.png");
            Sprite iconSkillXiaWind = Load(HoyoDir + "hoyo_icon_skill_xia_wind.png");
            Sprite iconSkillXiaFist = Load(HoyoDir + "hoyo_icon_skill_xia_fist.png");
            Sprite iconSkillZhuo = Load(HoyoDir + "hoyo_icon_skill_zhuo.png");
            Sprite iconShop = Load(HoyoDir + "hoyo_icon_shop.png");
            Sprite iconTeam = Load(HoyoDir + "hoyo_icon_team.png");
            Sprite iconCrystal = Load("Assets/_Game/Art/Props/prop_magic_crystal.png");
            Sprite tachieLuoClassic = Load("Assets/_Game/Art/Tachie/tachie_luo_classic.png");
            Sprite tachieXiaClassic = Load("Assets/_Game/Art/Tachie/tachie_xia_classic.png");
            Sprite tachieXiaWind = Load("Assets/_Game/Art/Tachie/tachie_xia_wind.png");
            Sprite tachieZhuoNinja = Load("Assets/_Game/Art/Tachie/tachie_zhuo_ninja.png");

            var canvasGo = new GameObject("AdaptiveGameCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var mobAdapter = canvasGo.AddComponent<MobileUiAdapter>();
            mobAdapter.canvasScaler = scaler;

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
            // 1. HUD ROOT
            // =========================================================================
            var hudGo = CreateRect("HudRoot", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hud = hudGo.gameObject.AddComponent<HudView>();
            hud.luoPortrait = luoPort;
            hud.luoRagePortrait = luoRagePort;
            hud.xiaPortrait = xiaPort;
            hud.xiaWindPortrait = xiaWindPort != null ? xiaWindPort : xiaPort;
            hud.zhuoPortrait = zhuoPort != null ? zhuoPort : xiaPort;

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

            var escBadge = CreateKeycap(hudGo, keycapPill, displayFont, "ESC", new Vector2(0f, 1f), new Vector2(43f, -72f), new Vector2(46f, 20f));
            hud.pauseKeycapBadge = escBadge.gameObject;

            // V27 Top-Left Shop Medallion + Magic Crystal Counter Pill
            var shopBtnRt = CreateRect("BtnShop", hudGo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -14f), new Vector2(54f, 54f));
            shopBtnRt.pivot = new Vector2(0f, 1f);
            var shopBg = shopBtnRt.gameObject.AddComponent<Image>();
            shopBg.sprite = circleRing;
            shopBg.color = ChampagneGold;
            shopBg.raycastTarget = true;
            var shopBtn = shopBtnRt.gameObject.AddComponent<Button>();
            shopBtn.targetGraphic = shopBg;
            AddIcon(shopBtnRt, "ShopGlyph", iconShop != null ? iconShop : starDiamond, new Vector2(30f, 30f), Vector2.zero, Color.white);
            var shopPulseRt = CreateRect("ShopPulseRing", shopBtnRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
            shopPulseRt.pivot = new Vector2(0.5f, 0.5f);
            var shopPulseImg = shopPulseRt.gameObject.AddComponent<Image>();
            shopPulseImg.sprite = ringSpr;
            shopPulseImg.color = ChampagneGold;
            shopPulseImg.raycastTarget = false;
            shopPulseImg.enabled = false;
            CreateKeycap(shopBtnRt, keycapPill, displayFont, "商城", new Vector2(0.5f, 0f), new Vector2(0f, -13f), new Vector2(52f, 22f));
            hud.shopButtonRoot = shopBtnRt.gameObject;
            hud.shopButton = shopBtn;
            hud.shopTutorialPulseRing = shopPulseImg;
            shopBtnRt.gameObject.SetActive(false);

            // V28 Top-Left Team Setup Medallion (next to Shop!)
            var teamBtnRt = CreateRect("BtnTeam", hudGo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(152f, -14f), new Vector2(54f, 54f));
            teamBtnRt.pivot = new Vector2(0f, 1f);
            var teamBg = teamBtnRt.gameObject.AddComponent<Image>();
            teamBg.sprite = circleRing;
            teamBg.color = AstralCyan;
            teamBg.raycastTarget = true;
            var teamBtn = teamBtnRt.gameObject.AddComponent<Button>();
            teamBtn.targetGraphic = teamBg;
            AddIcon(teamBtnRt, "TeamGlyph", iconTeam != null ? iconTeam : starDiamond, new Vector2(30f, 30f), Vector2.zero, Color.white);
            var teamPulseRt = CreateRect("TeamPulseRing", teamBtnRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
            teamPulseRt.pivot = new Vector2(0.5f, 0.5f);
            var teamPulseImg = teamPulseRt.gameObject.AddComponent<Image>();
            teamPulseImg.sprite = ringSpr;
            teamPulseImg.color = ChampagneGold;
            teamPulseImg.raycastTarget = false;
            teamPulseImg.enabled = false;
            CreateKeycap(teamBtnRt, keycapPill, displayFont, "配队", new Vector2(0.5f, 0f), new Vector2(0f, -13f), new Vector2(52f, 22f));
            hud.teamButtonRoot = teamBtnRt.gameObject;
            hud.teamButton = teamBtn;
            hud.teamTutorialPulseRing = teamPulseImg;
            teamBtnRt.gameObject.SetActive(false);

            var cryPill = CreateImageRect("CrystalCounterPill", hudGo, keycapPill, new Color(0.08f, 0.11f, 0.19f, 0.90f),
                new Vector2(0f, 1f), new Vector2(220f, -22f), new Vector2(124f, 38f), sliced: true);
            cryPill.pivot = new Vector2(0f, 1f);
            AddIcon(cryPill, "CrystalIcon", iconCrystal, new Vector2(24f, 24f), new Vector2(-38f, 0f), Color.white);
            hud.crystalCountText = CreateGoldDisplayText("CrystalCount", cryPill, displayFont, 20, TextAnchor.MiddleRight,
                new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(72f, 28f));
            hud.crystalCountText.rectTransform.pivot = new Vector2(1f, 0.5f);
            hud.crystalCountText.text = "0";
            hud.crystalPillRoot = cryPill.gameObject;
            cryPill.gameObject.SetActive(false);

            // V27 Genshin-Style [F] World Pickup Prompt (clickable on Android!)
            var pickPrompt = CreateImageRect("PickupPromptPill", hudGo, panelCard, new Color(0.07f, 0.10f, 0.17f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(240f, -28f), new Vector2(212f, 46f), sliced: true);
            pickPrompt.pivot = new Vector2(0.5f, 0.5f);
            var pickImg = pickPrompt.GetComponent<Image>();
            pickImg.raycastTarget = true;
            var pickBtn = pickPrompt.gameObject.AddComponent<Button>();
            pickBtn.targetGraphic = pickImg;
            hud.pickupPromptButton = pickBtn;
            var fKeyBadge = CreateKeycap(pickPrompt, keycapPill, displayFont, "F", new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(30f, 26f));
            hud.pickupKeycapBadge = fKeyBadge.gameObject;
            hud.pickupPromptIconImg = AddIcon(pickPrompt, "PickupIcon", iconCrystal, new Vector2(26f, 26f), new Vector2(-42f, 0f), Color.white);
            hud.pickupPromptLabelText = CreateIvoryText("PickupLabel", pickPrompt, displayFont, 19, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(118f, 30f));
            hud.pickupPromptLabelText.rectTransform.pivot = new Vector2(0f, 0.5f);
            hud.pickupPromptLabelText.text = "拾取 魔晶";
            hud.crystalIconSprite = iconCrystal;
            hud.potionIconSprite = iconPotion;
            hud.pickupPromptRoot = pickPrompt.gameObject;
            pickPrompt.gameObject.SetActive(false);

            // --- 1B. Top-Center Borderless Genshin Boss Bar ---
            var bossRoot = CreateRect("BossHudRoot", hudGo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(680f, 70f));
            bossRoot.pivot = new Vector2(0.5f, 1f);
            hud.bossBarRoot = bossRoot.gameObject;

            var bNameRow = CreateRect("BossNameRow", bossRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(640f, 32f));
            bNameRow.pivot = new Vector2(0.5f, 1f);
            hud.bossNameText = CreateGoldDisplayText("BossName", bNameRow, displayFont, 26, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 32f));
            hud.bossNameText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            CreateSolidRect("BossWingL", bNameRow, SoftGoldLine, new Vector2(0.5f, 0.5f), new Vector2(-190f, 0f), new Vector2(160f, 1.5f));
            CreateSolidRect("BossWingR", bNameRow, SoftGoldLine, new Vector2(0.5f, 0.5f), new Vector2(190f, 0f), new Vector2(160f, 1.5f));
            AddIcon(bNameRow, "BossStarL", starDiamond, new Vector2(14f, 14f), new Vector2(-102f, 0f), ChampagneGold);
            AddIcon(bNameRow, "BossStarR", starDiamond, new Vector2(14f, 14f), new Vector2(102f, 0f), ChampagneGold);

            var bHpTrack = CreateImageRect("BossHpTrack", bossRoot, barTrack, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(640f, 16f), sliced: true);
            bHpTrack.pivot = new Vector2(0.5f, 1f);
            hud.bossHpGhostFillImg = CreateFillBar("BossHpGhost", bHpTrack, barFill, new Color(1f, 0.94f, 0.86f, 0.82f), 632f, 10f);
            hud.bossHpFillImg = CreateFillBar("BossHpFill", bHpTrack, barFill, new Color(0.90f, 0.28f, 0.26f, 1f), 632f, 10f);
            bossRoot.gameObject.SetActive(false);

            // --- 1C. Transient Callout Banner ---
            var calloutRoot = CreateImageRect("CombatCalloutRoot", hudGo, gradLeft, new Color(0.08f, 0.11f, 0.18f, 0.0f),
                new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(960f, 54f), sliced: false);
            calloutRoot.pivot = new Vector2(0.5f, 1f);
            hud.calloutRoot = calloutRoot.gameObject;
            var callBg = CreateSolidRect("CalloutBand", calloutRoot, new Color(0.06f, 0.08f, 0.14f, 0.62f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 46f));
            CreateSolidRect("CallLineTop", callBg, SoftGoldLine, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(680f, 1.5f));
            CreateSolidRect("CallLineBot", callBg, SoftGoldLine, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(680f, 1.5f));
            hud.calloutText = CreateGoldDisplayText("CombatCallout", calloutRoot, displayFont, 25, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 46f));
            hud.calloutText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            calloutRoot.gameObject.SetActive(false);

            // --- 1D. Bottom-Center Active Character Vitality & Stamina ---
            var vitalsRoot = CreateRect("ActiveVitalsRoot", hudGo, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(400f, 64f));
            vitalsRoot.pivot = new Vector2(0.5f, 0f);
            hud.activeVitalsRoot = vitalsRoot.gameObject;

            hud.activeHeroNameText = CreateIvoryText("ActiveHeroName", vitalsRoot, displayFont, 22, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(6f, 0f), new Vector2(200f, 28f));
            hud.activeHeroNameText.rectTransform.pivot = new Vector2(0f, 1f);
            hud.activeHeroNameText.text = Loc.HeroName(HeroId.Xia);

            hud.hpNumberText = CreateIvoryText("HpNumbers", vitalsRoot, displayFont, 19, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(-6f, -2f), new Vector2(180f, 26f));
            hud.hpNumberText.rectTransform.pivot = new Vector2(1f, 1f);
            hud.hpNumberText.text = "180 / 180";

            var hpTrack = CreateImageRect("HpTrack", vitalsRoot, barTrack, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(396f, 14f), sliced: true);
            hpTrack.pivot = new Vector2(0.5f, 1f);
            hud.hpGhostFillImg = CreateFillBar("HpGhostFill", hpTrack, barFill, new Color(1f, 0.96f, 0.88f, 0.82f), 388f, 8f);
            hud.hpFillImg = CreateFillBar("HpMainFill", hpTrack, barFill, EmeraldHp, 388f, 8f);

            var dashTrack = CreateImageRect("DashStaminaTrack", vitalsRoot, barTrack, new Color(1f, 1f, 1f, 0.88f),
                new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(208f, 8f), sliced: true);
            dashTrack.pivot = new Vector2(0.5f, 1f);
            hud.dashBarRoot = dashTrack.gameObject;
            hud.dashChargeImgs = new Image[1];
            hud.dashChargeImgs[0] = CreateFillBar("DashPip_0", dashTrack, barFill, AstralCyan, 202f, 4f);
            dashTrack.gameObject.SetActive(false);

            // --- 1E. Right-Center Genshin Vertical Party Roster (3 dynamic slots) ---
            var partyRoot = CreateRect("PartyRosterRoot", hudGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 88f), new Vector2(252f, 256f));
            partyRoot.pivot = new Vector2(1f, 0.5f);
            hud.partyListRoot = partyRoot.gameObject;
            hud.partyRowRoots = new GameObject[3];
            hud.partyRowButtons = new Button[3];
            hud.partyPortraits = new Image[3];
            hud.partyRingBorders = new Image[3];
            hud.partyActiveMarkers = new GameObject[3];
            hud.partyNameTexts = new Text[3];
            hud.partyHpFillImgs = new Image[3];
            hud.partySwapCdOverlays = new Image[3];
            hud.partyTabKeyBadges = new GameObject[3];

            for (int i = 0; i < 3; i++)
            {
                float rowY = -i * 84f;
                Sprite initPort = i == 0 ? xiaPort : (i == 1 ? luoPort : zhuoPort);
                string initName = Loc.HeroName(i == 0 ? HeroId.Xia : (i == 1 ? HeroId.Luo : HeroId.Zhuo));

                var rowRt = CreateImageRect($"PartyRow_{i}", partyRoot, gradRight, new Color(0.85f, 0.90f, 1f, 0.98f),
                    new Vector2(1f, 1f), new Vector2(0f, rowY), new Vector2(246f, 68f), sliced: false);
                rowRt.pivot = new Vector2(1f, 1f);
                rowRt.GetComponent<Image>().raycastTarget = true;
                var rowBtn = rowRt.gameObject.AddComponent<Button>();
                rowBtn.transition = Selectable.Transition.None;
                rowBtn.targetGraphic = rowRt.GetComponent<Image>();
                hud.partyRowRoots[i] = rowRt.gameObject;
                hud.partyRowButtons[i] = rowBtn;

                var markerGo = CreateImageRect("ActiveMarker", rowRt, starDiamond, ChampagneGold,
                    new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(16f, 16f), sliced: false);
                markerGo.pivot = new Vector2(0.5f, 0.5f);
                hud.partyActiveMarkers[i] = markerGo.gameObject;

                var pName = CreateIvoryText("HeroName", rowRt, displayFont, 20, TextAnchor.MiddleRight,
                    new Vector2(1f, 1f), new Vector2(-80f, -11f), new Vector2(132f, 26f));
                pName.rectTransform.pivot = new Vector2(1f, 1f);
                pName.text = initName;
                hud.partyNameTexts[i] = pName;

                var pTrack = CreateImageRect("MiniHpTrack", rowRt, barTrack, new Color(1f, 1f, 1f, 0.85f),
                    new Vector2(1f, 0f), new Vector2(-80f, 16f), new Vector2(118f, 8f), sliced: true);
                pTrack.pivot = new Vector2(1f, 0f);
                hud.partyHpFillImgs[i] = CreateFillBar("MiniHpFill", pTrack, barFill, EmeraldHp, 112f, 4f);

                var medRt = CreateRect("PortraitMedallion", rowRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-38f, 0f), new Vector2(58f, 58f));
                medRt.pivot = new Vector2(0.5f, 0.5f);
                hud.partyPortraits[i] = CreateMaskedPortrait(medRt, circleFill, initPort, 50f);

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

                var tabBadge = CreateKeycap(rowRt, keycapPill, displayFont, $"{i + 1}", new Vector2(1f, 0f), new Vector2(-38f, 6f), new Vector2(30f, 19f));
                hud.partyTabKeyBadges[i] = tabBadge.gameObject;
                if (i == 2) rowRt.gameObject.SetActive(false);
            }
            partyRoot.gameObject.SetActive(false);

            // --- 1F. Bottom-Right Desktop Medallion Action Dock ---
            var dockRoot = CreateRect("DesktopActionDock", hudGo, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(404f, 114f));
            dockRoot.pivot = new Vector2(1f, 0f);
            hud.desktopActionDockRoot = dockRoot.gameObject;

            var atkMed = CreateImageRect("AttackMedallion", dockRoot, circleRing, Color.white,
                new Vector2(1f, 0f), new Vector2(-44f, 54f), new Vector2(86f, 86f), sliced: false);
            atkMed.pivot = new Vector2(0.5f, 0.5f);
            AddIcon(atkMed, "AttackIcon", iconAttack, new Vector2(48f, 48f), Vector2.zero, IvoryText);
            CreateKeycap(atkMed, keycapPill, displayFont, "J", new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(30f, 20f));
            hud.attackSkillRoot = atkMed.gameObject;
            atkMed.gameObject.SetActive(false);

            var skillMed = CreateImageRect("SkillMedallion", dockRoot, circleRing, ChampagneGold,
                new Vector2(1f, 0f), new Vector2(-140f, 48f), new Vector2(74f, 74f), sliced: false);
            skillMed.pivot = new Vector2(0.5f, 0.5f);
            var skillImg = skillMed.GetComponent<Image>();
            skillImg.raycastTarget = true;
            var skillBtn = skillMed.gameObject.AddComponent<Button>();
            skillBtn.targetGraphic = skillImg;
            hud.skillSlotRoot = skillMed.gameObject;
            hud.skillHudButton = skillBtn;
            hud.luoSkillIcon = iconSkillLuo != null ? iconSkillLuo : iconAttack;
            hud.xiaWindSkillIcon = iconSkillXiaWind != null ? iconSkillXiaWind : hud.luoSkillIcon;
            hud.xiaFistSkillIcon = iconSkillXiaFist != null ? iconSkillXiaFist : hud.luoSkillIcon;
            hud.zhuoSkillIcon = iconSkillZhuo != null ? iconSkillZhuo : hud.luoSkillIcon;
            hud.skillIconImg = AddIcon(skillMed, "SkillIcon", hud.luoSkillIcon, new Vector2(46f, 46f), Vector2.zero, Color.white);
            var recastRt = CreateRect("SkillRecastGlowRing", skillMed, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));
            recastRt.pivot = new Vector2(0.5f, 0.5f);
            hud.skillRecastGlowRing = recastRt.gameObject.AddComponent<Image>();
            hud.skillRecastGlowRing.sprite = ringSpr;
            hud.skillRecastGlowRing.color = new Color(1f, 0.34f, 0.38f, 0.95f);
            hud.skillRecastGlowRing.raycastTarget = false;
            hud.skillRecastGlowRing.enabled = false;
            var sCdRt = CreateRect("SkillCdOverlay", skillMed, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            sCdRt.pivot = new Vector2(0.5f, 0.5f);
            hud.skillCdOverlay = sCdRt.gameObject.AddComponent<Image>();
            hud.skillCdOverlay.sprite = circleFill;
            hud.skillCdOverlay.color = new Color(0.05f, 0.08f, 0.14f, 0.76f);
            hud.skillCdOverlay.type = Image.Type.Filled;
            hud.skillCdOverlay.fillMethod = Image.FillMethod.Radial360;
            hud.skillCdOverlay.fillAmount = 0f;
            hud.skillCdOverlay.raycastTarget = false;
            hud.skillCdText = CreateIvoryText("SkillCdText", skillMed, displayFont, 18, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 28f));
            hud.skillCdText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hud.skillCdText.enabled = false;
            CreateKeycap(skillMed, keycapPill, displayFont, "E", new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(30f, 20f));
            skillMed.gameObject.SetActive(false);

            var dodgeMed = CreateImageRect("DodgeMedallion", dockRoot, circleRing, Color.white,
                new Vector2(1f, 0f), new Vector2(-228f, 46f), new Vector2(68f, 68f), sliced: false);
            dodgeMed.pivot = new Vector2(0.5f, 0.5f);
            AddIcon(dodgeMed, "DodgeIcon", iconDodge, new Vector2(38f, 38f), Vector2.zero, AstralCyan);
            var dCdRt = CreateRect("DodgeCdOverlay", dodgeMed, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f));
            dCdRt.pivot = new Vector2(0.5f, 0.5f);
            hud.dodgeCdOverlay = dCdRt.gameObject.AddComponent<Image>();
            hud.dodgeCdOverlay.sprite = circleFill;
            hud.dodgeCdOverlay.color = new Color(0.05f, 0.08f, 0.14f, 0.70f);
            hud.dodgeCdOverlay.type = Image.Type.Filled;
            hud.dodgeCdOverlay.fillMethod = Image.FillMethod.Radial360;
            hud.dodgeCdOverlay.fillAmount = 0f;
            hud.dodgeCdOverlay.raycastTarget = false;
            CreateKeycap(dodgeMed, keycapPill, displayFont, "K", new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(30f, 20f));
            hud.dodgeSkillRoot = dodgeMed.gameObject;
            dodgeMed.gameObject.SetActive(false);

            var potMed = CreateImageRect("PotionSlot", dockRoot, circleRing, Color.white,
                new Vector2(1f, 0f), new Vector2(-314f, 46f), new Vector2(70f, 70f), sliced: false);
            potMed.pivot = new Vector2(0.5f, 0.5f);
            var potImg = potMed.GetComponent<Image>();
            potImg.raycastTarget = true;
            var potBtn = potMed.gameObject.AddComponent<Button>();
            potBtn.targetGraphic = potImg;
            hud.potionSlotRoot = potMed.gameObject;
            hud.potionHudButton = potBtn;
            hud.potionIconImg = AddIcon(potMed, "PotionIcon", iconPotion, new Vector2(40f, 40f), new Vector2(0f, 2f), Color.white);
            var potCntBadge = CreateImageRect("CountBadge", potMed, keycapPill, Color.white,
                new Vector2(1f, 1f), new Vector2(-2f, -2f), new Vector2(36f, 20f), sliced: true);
            potCntBadge.pivot = new Vector2(1f, 1f);
            hud.potionCountText = CreatePlainText("PotionCount", potCntBadge, displayFont, 13, TextAnchor.MiddleCenter,
                new Color(0.58f, 0.96f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 18f));
            hud.potionCountText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hud.potionCountText.text = "x3";
            CreateKeycap(potMed, keycapPill, displayFont, "Q", new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(30f, 20f));
            potMed.gameObject.SetActive(false);

            var popRoot = CreateRect("FloatingCombatTextRoot", hudGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var popMgr = popRoot.gameObject.AddComponent<FloatingCombatText2D>();
            popMgr.containerRect = popRoot;
            popMgr.font = displayFont;

            // =========================================================================
            // 2. DIALOGUE, QUEST TRACKER, LETTERBOX & BOSS CARD
            // =========================================================================
            var dlgRt = CreateRect("DialogueImmersionLayer", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dlgView = dlgRt.gameObject.AddComponent<DialogueBannerView>();
            dlgView.luoPortrait = luoPort;
            dlgView.luoRagePortrait = luoRagePort;
            dlgView.xiaPortrait = xiaPort;
            dlgView.zhuoPortrait = zhuoPort != null ? zhuoPort : xiaPort;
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

            var bossCard = CreateSolidRect("BossIntroCard", dlgRt, new Color(0.05f, 0.07f, 0.13f, 0.88f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(1180f, 140f));
            bossCard.pivot = new Vector2(0.5f, 0.5f);
            CreateSolidRect("BossCardLineTop", bossCard, SoftGoldLine, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(880f, 1.5f));
            CreateSolidRect("BossCardLineBot", bossCard, SoftGoldLine, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(880f, 1.5f));
            AddIcon(bossCard, "BossIntroStarL", starDiamond, new Vector2(22f, 22f), new Vector2(-210f, 16f), ChampagneGold);
            AddIcon(bossCard, "BossIntroStarR", starDiamond, new Vector2(22f, 22f), new Vector2(210f, 16f), ChampagneGold);
            dlgView.bossCardRoot = bossCard.gameObject;
            dlgView.bossCardTitleText = CreateGoldDisplayText("BossCardTitle", bossCard, displayFont, 52, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(760f, 64f));
            dlgView.bossCardTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.bossCardSubText = CreateIvoryText("BossCardSub", bossCard, uiFont, 22, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(760f, 32f));
            dlgView.bossCardSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bossCard.gameObject.SetActive(false);

            // Top-Left Borderless Quest Tracker
            var tutCard = CreateImageRect("TutorialObjectiveCard", dlgRt, gradLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(16f, -114f), new Vector2(492f, 98f), sliced: false);
            tutCard.pivot = new Vector2(0f, 1f);
            var accentRt = CreateSolidRect("AccentBar", tutCard, ChampagneGold, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 0f));
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.offsetMin = new Vector2(0f, 8f);
            accentRt.offsetMax = new Vector2(3f, -8f);
            var questStar = AddIcon(tutCard, "QuestStar", starDiamond, new Vector2(20f, 20f), new Vector2(22f, -26f), ChampagneGold);
            var qsRt = questStar.rectTransform;
            qsRt.anchorMin = new Vector2(0f, 1f);
            qsRt.anchorMax = new Vector2(0f, 1f);
            qsRt.pivot = new Vector2(0.5f, 0.5f);
            qsRt.anchoredPosition = new Vector2(22f, -26f);
            qsRt.sizeDelta = new Vector2(20f, 20f);
            dlgView.tutorialCardRoot = tutCard.gameObject;
            dlgView.tutorialTitleText = CreateGoldDisplayText("TutTitle", tutCard, displayFont, 20, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), Vector2.zero, new Vector2(428f, 28f));
            var ttRt = dlgView.tutorialTitleText.rectTransform;
            ttRt.anchorMin = new Vector2(0f, 1f);
            ttRt.anchorMax = new Vector2(1f, 1f);
            ttRt.pivot = new Vector2(0f, 1f);
            ttRt.offsetMin = new Vector2(42f, -42f);
            ttRt.offsetMax = new Vector2(-16f, -12f);
            dlgView.tutorialBodyText = CreateIvoryText("TutBody", tutCard, uiFont, 17, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), Vector2.zero, new Vector2(428f, 46f));
            var tbRt = dlgView.tutorialBodyText.rectTransform;
            tbRt.anchorMin = new Vector2(0f, 0f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0f, 1f);
            tbRt.offsetMin = new Vector2(42f, 10f);
            tbRt.offsetMax = new Vector2(-16f, -44f);
            dlgView.tutorialBodyText.lineSpacing = 1.20f;
            tutCard.gameObject.SetActive(false);

            var tutClickRt = CreateRect("TutorialClickCatcher", dlgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tutClickImg = tutClickRt.gameObject.AddComponent<Image>();
            tutClickImg.color = new Color(0f, 0f, 0f, 0.04f);
            tutClickImg.raycastTarget = true;
            var tutClickBtn = tutClickRt.gameObject.AddComponent<Button>();
            tutClickBtn.transition = Selectable.Transition.None;
            tutClickRt.gameObject.SetActive(false);
            dlgView.tutorialClickCatcherButton = tutClickBtn;

            // Borderless Bottom Dialogue Scrim
            var dlgScrim = CreateImageRect("RpgDialogueBanner", canvasGo.transform, gradBottom, Color.white,
                Vector2.zero, Vector2.zero, new Vector2(0f, 238f), sliced: false);
            dlgScrim.anchorMin = new Vector2(0f, 0f);
            dlgScrim.anchorMax = new Vector2(1f, 0f);
            dlgScrim.pivot = new Vector2(0.5f, 0f);
            dlgScrim.anchoredPosition = Vector2.zero;
            dlgScrim.sizeDelta = new Vector2(0f, 238f);
            dlgView.dialogueRoot = dlgScrim.gameObject;

            var dlgContent = CreateRect("DialogueContent", dlgScrim, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1060f, 154f));
            dlgContent.pivot = new Vector2(0.5f, 0f);

            var spkFrame = CreateRect("SpeakerFrameRoot", dlgContent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(52f, 10f), new Vector2(96f, 96f));
            spkFrame.pivot = new Vector2(0.5f, 0.5f);
            dlgView.speakerFrameRoot = spkFrame.gameObject;
            dlgView.speakerPortraitImg = CreateMaskedPortrait(spkFrame, circleFill, luoPort, 86f);
            CreateImageRect("SpeakerRing", spkFrame, ringSpr, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f), sliced: false).pivot = new Vector2(0.5f, 0.5f);

            var textBlock = CreateRect("DialogueTextBlock", dlgContent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            textBlock.offsetMin = new Vector2(120f, 10f);
            textBlock.offsetMax = new Vector2(0f, -10f);
            dlgView.dialogueTextBlockRect = textBlock;

            dlgView.speakerNameText = CreateGoldDisplayText("SpeakerName", textBlock, displayFont, 26, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(680f, 32f));
            dlgView.speakerNameText.rectTransform.pivot = new Vector2(0f, 1f);

            var dlgRule = CreateSolidRect("SpeakerRule", textBlock, SoftGoldLine, new Vector2(0f, 1f), new Vector2(0f, -42f), new Vector2(940f, 1.5f));
            dlgRule.anchorMin = new Vector2(0f, 1f);
            dlgRule.anchorMax = new Vector2(1f, 1f);
            dlgRule.pivot = new Vector2(0.5f, 1f);
            dlgRule.sizeDelta = new Vector2(0f, 1.5f);

            dlgView.dialogueBodyText = CreateIvoryText("DialogueBody", textBlock, uiFont, 23, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, -54f), new Vector2(940f, 68f));
            var dlgBodyRt = dlgView.dialogueBodyText.rectTransform;
            dlgBodyRt.anchorMin = new Vector2(0f, 1f);
            dlgBodyRt.anchorMax = new Vector2(1f, 1f);
            dlgBodyRt.pivot = new Vector2(0.5f, 1f);
            dlgBodyRt.sizeDelta = new Vector2(0f, 68f);
            dlgView.dialogueBodyText.lineSpacing = 1.30f;
            mobAdapter.activeVitalsRt = vitalsRoot;
            mobAdapter.partyRosterRt = partyRoot;
            mobAdapter.tutorialCardRt = tutCard;
            mobAdapter.tutorialBodyRt = dlgView.tutorialBodyText.rectTransform;
            mobAdapter.dialogueScrimRt = dlgScrim;
            mobAdapter.dialogueContentRt = dlgContent;
            mobAdapter.dialogueBodyRt = dlgView.dialogueBodyText.rectTransform;

            var dlgStar = AddIcon(dlgContent, "ContinueStar", starDiamond, new Vector2(16f, 16f), new Vector2(360f, -59f), ChampagneGold);
            dlgView.dialogueContinueStar = dlgStar;
            dlgView.dialogueSkipText = CreateIvoryText("DialogueSkip", dlgContent, displayFont, 16, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(204f, 22f));
            dlgView.dialogueSkipText.rectTransform.pivot = new Vector2(1f, 0f);
            dlgView.dialogueSkipText.color = ChampagneGold;
            dlgView.backlogButton = CreateSlatePillButton("BtnDialogueBacklog", dlgContent, btnSlate, displayFont, "回顾", 18, IvoryText,
                new Vector2(1f, 1f), new Vector2(-52f, -6f), new Vector2(104f, 44f), out dlgView.backlogButtonText);
            dlgScrim.gameObject.SetActive(false);

            var parryCard = CreateImageRect("InteractiveParryPrompt", dlgRt, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(680f, 108f), sliced: true);
            parryCard.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptRoot = parryCard.gameObject;
            dlgView.parryPromptTitleText = CreateGoldDisplayText("ParryPromptTitle", parryCard, displayFont, 30, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(620f, 38f));
            dlgView.parryPromptTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptBodyText = CreateIvoryText("ParryPromptBody", parryCard, uiFont, 20, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(620f, 34f));
            dlgView.parryPromptBodyText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            parryCard.gameObject.SetActive(false);

            var fadeRt = CreateRect("ScreenFadeOverlay", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fadeRt.SetAsLastSibling();
            var fadeImg = fadeRt.gameObject.AddComponent<Image>();
            fadeImg.color = new Color(0f, 0f, 0f, 0f);
            fadeImg.raycastTarget = false;
            fadeRt.gameObject.SetActive(false);
            dlgView.screenFadeOverlay = fadeImg;

            // =========================================================================
            // 3. MOBILE TOUCH CONTROLS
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
            touchCtrl.attackPad = CreateTouchPad("Pad_Attack", touchRoot, circleRing, iconAttack, displayFont, "攻击",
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

            touchCtrl.dashPad = CreateTouchPad("Pad_Dash", touchRoot, circleRing, iconDodge, displayFont, "闪避",
                new Vector2(-288f, 254f), 122f, glassDark, AstralCyan, out _);
            touchCtrl.swapPad = CreateTouchPad("Pad_Swap", touchRoot, circleRing, iconSwap, displayFont, "换人",
                new Vector2(-114f, 298f), 126f, glassDark, ChampagneGold, out touchCtrl.swapLabelText);
            var swapRingRt = CreateRect("SwapHighlightRing", touchCtrl.swapPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(146f, 146f));
            swapRingRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.swapHighlightRing = swapRingRt.gameObject.AddComponent<Image>();
            touchCtrl.swapHighlightRing.sprite = ringSpr;
            touchCtrl.swapHighlightRing.color = ChampagneGold;
            touchCtrl.swapHighlightRing.raycastTarget = false;
            touchCtrl.swapHighlightRing.enabled = false;

            touchCtrl.weaponPad = CreateTouchPad("Pad_Weapon", touchRoot, circleRing, iconAttack, displayFont, "WPN",
                new Vector2(-438f, 198f), 112f, glassDark, IvoryText, out _);
            touchCtrl.ultPad = CreateTouchPad("Pad_Ult", touchRoot, circleRing, starDiamond, displayFont, "ULT",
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

            touchCtrl.potionPad = CreateTouchPad("Pad_Potion", touchRoot, circleRing, iconPotion, displayFont, "喝药",
                new Vector2(-426f, 186f), 118f, new Color(0.14f, 0.24f, 0.22f, 0.88f), Color.white, out touchCtrl.potionLabelText);
            touchCtrl.potionPad.gameObject.SetActive(false);

            touchCtrl.skillPad = CreateTouchPad("Pad_Skill", touchRoot, circleRing, iconSkillLuo != null ? iconSkillLuo : iconAttack, displayFont, "技能",
                new Vector2(-246f, 392f), 122f, new Color(0.18f, 0.14f, 0.09f, 0.88f), ChampagneGold, out touchCtrl.skillLabelText);
            touchCtrl.luoSkillIcon = iconSkillLuo != null ? iconSkillLuo : iconAttack;
            touchCtrl.xiaWindSkillIcon = iconSkillXiaWind != null ? iconSkillXiaWind : touchCtrl.luoSkillIcon;
            touchCtrl.xiaFistSkillIcon = iconSkillXiaFist != null ? iconSkillXiaFist : touchCtrl.luoSkillIcon;
            touchCtrl.zhuoSkillIcon = iconSkillZhuo != null ? iconSkillZhuo : touchCtrl.luoSkillIcon;
            var tSkillIconTf = touchCtrl.skillPad.transform.Find("Icon");
            if (tSkillIconTf != null)
                touchCtrl.skillIconImg = tSkillIconTf.GetComponent<Image>();
            var tSkillCdRt = CreateRect("SkillCdOverlay", touchCtrl.skillPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
            tSkillCdRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.skillCdOverlay = tSkillCdRt.gameObject.AddComponent<Image>();
            touchCtrl.skillCdOverlay.sprite = circleFill;
            touchCtrl.skillCdOverlay.color = new Color(0.05f, 0.08f, 0.14f, 0.76f);
            touchCtrl.skillCdOverlay.type = Image.Type.Filled;
            touchCtrl.skillCdOverlay.fillMethod = Image.FillMethod.Radial360;
            touchCtrl.skillCdOverlay.fillAmount = 0f;
            touchCtrl.skillCdOverlay.raycastTarget = false;
            touchCtrl.skillPad.gameObject.SetActive(false);

            touchCtrl.pickupPad = CreateTouchPad("Pad_Pickup", touchRoot, circleRing, iconCrystal != null ? iconCrystal : starDiamond, displayFont, "拾取",
                new Vector2(-426f, 316f), 114f, new Color(0.10f, 0.18f, 0.24f, 0.90f), AstralCyan, out touchCtrl.pickupLabelText);
            touchCtrl.pickupPad.gameObject.SetActive(false);

            // =========================================================================
            // 4. OPENING CUTSCENE, TITLE (BESPOKE LOGO!), PAUSE, SETTINGS, SAVES
            // =========================================================================
            var flow = canvasGo.AddComponent<GameFlowUiController>();
            flow.hudRoot = hudGo.gameObject;
            flow.touchControls = touchCtrl;
            flow.luoPortrait = luoPort;
            flow.luoRagePortrait = luoRagePort;
            flow.xiaPortrait = xiaPort;

            flow.openingCutscene = BuildOpeningCutsceneOverlay(canvasGo.transform, uiFont, displayFont,
                btnSlate, gradLeft, gradBottom, circleFill, ringSpr, starDiamond,
                luoPort, xiaPort, tricksterPort, guardPort, wuPort, hudGo.gameObject, mobAdapter);

            // --- 4A. Title Screen (Bespoke Sculpted Title Logo floating over open dusk street!) ---
            var titlePnl = CreateModalBackdrop("TitleOverlay", canvasGo.transform, new Color(0.04f, 0.05f, 0.10f, 0.14f));
            flow.titlePanel = titlePnl.gameObject;
            var titleScrim = CreateImageRect("TitleBottomScrim", titlePnl, gradBottom, Color.white,
                Vector2.zero, Vector2.zero, new Vector2(0f, 420f), sliced: false);
            titleScrim.anchorMin = new Vector2(0f, 0f);
            titleScrim.anchorMax = new Vector2(1f, 0f);
            titleScrim.pivot = new Vector2(0.5f, 0f);
            titleScrim.anchoredPosition = Vector2.zero;
            titleScrim.sizeDelta = new Vector2(0f, 420f);

            var logoRt = CreateImageRect("TitleLogoGraphic", titlePnl, titleLogoSpr, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 198f), new Vector2(1140f, 307f), sliced: false);
            logoRt.pivot = new Vector2(0.5f, 0.5f);
            logoRt.GetComponent<Image>().preserveAspect = true;

            // Keep legacy titleMainText hidden when sculpted logo graphic is present (fallback safe)
            flow.titleMainText = CreateGoldDisplayText("TitleMain", titlePnl, displayFont, 58, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1460f, 80f));
            flow.titleMainText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            if (titleLogoSpr != null) flow.titleMainText.gameObject.SetActive(false);

            flow.titleSubText = CreateIvoryText("TitleSub", titlePnl, uiFont, 24, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(900f, 38f));
            flow.titleSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.titleSubText.gameObject.SetActive(false);

            flow.startNewButton = CreateIvoryPillButton("BtnStartNew", titlePnl, btnIvory, displayFont, "开始新游戏", 26,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(348f, 64f), out flow.startNewBtnText);
            AddIcon(flow.startNewButton.transform, "BtnStarL", starDiamond, new Vector2(14f, 14f), new Vector2(-132f, 0f), new Color(0.76f, 0.62f, 0.32f, 0.92f));
            AddIcon(flow.startNewButton.transform, "BtnStarR", starDiamond, new Vector2(14f, 14f), new Vector2(132f, 0f), new Color(0.76f, 0.62f, 0.32f, 0.92f));

            flow.continueButton = CreateSlatePillButton("BtnContinue", titlePnl, btnSlate, displayFont, "继续闯关", 23, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -124f), new Vector2(348f, 54f), out flow.continueBtnText);

            flow.titleNoticeButton = CreateSlatePillButton("BtnTitleNotice", titlePnl, btnSlate, displayFont, "公告 / 更新", 22, IvoryText,
                new Vector2(1f, 0f), new Vector2(-136f, 238f), new Vector2(176f, 48f), out flow.titleNoticeBtnText);
            var noticeDotRt = CreateImageRect("NoticeUnreadDot", flow.titleNoticeButton.transform, circleFill, new Color(0.98f, 0.78f, 0.28f, 1f),
                new Vector2(1f, 1f), new Vector2(-10f, -8f), new Vector2(12f, 12f), sliced: false);
            noticeDotRt.pivot = new Vector2(0.5f, 0.5f);
            flow.titleNoticeUnreadDot = noticeDotRt.GetComponent<Image>();
            flow.titleNoticeUnreadDot.raycastTarget = false;

            flow.titleVersionText = CreatePlainText("TitleVersionText", titlePnl, uiFont, 18, TextAnchor.LowerLeft, MutedLightText,
                new Vector2(0f, 0f), new Vector2(28f, 22f), new Vector2(360f, 30f));
            flow.titleVersionText.rectTransform.pivot = new Vector2(0f, 0f);
            flow.titleVersionText.text = "v0.03 · r3";

            flow.titleSettingsButton = CreateSlatePillButton("BtnTitleSettings", titlePnl, btnSlate, displayFont, "设置", 22, IvoryText,
                new Vector2(1f, 0f), new Vector2(-136f, 178f), new Vector2(176f, 48f), out flow.titleSettingsBtnText);
            flow.titleSaveButton = CreateSlatePillButton("BtnTitleSaves", titlePnl, btnSlate, displayFont, "存档", 22, IvoryText,
                new Vector2(1f, 0f), new Vector2(-136f, 118f), new Vector2(176f, 48f), out flow.titleSaveBtnText);
            flow.titleQuitButton = CreateSlatePillButton("BtnTitleQuit", titlePnl, btnSlate, displayFont, "退出游戏", 22, CoralDangerText,
                new Vector2(1f, 0f), new Vector2(-136f, 58f), new Vector2(176f, 48f), out flow.titleQuitBtnText);

            // --- 4B. Pause Menu (Left-Docked Frosted Drawer) ---
            var pausePnl = CreateModalBackdrop("PauseOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.56f));
            flow.pausePanel = pausePnl.gameObject;

            var drawer = CreateSolidRect("PauseLeftDrawer", pausePnl, AstralSlateBg, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(440f, 0f));
            drawer.anchorMin = new Vector2(0f, 0f);
            drawer.anchorMax = new Vector2(0f, 1f);
            drawer.pivot = new Vector2(0f, 0.5f);
            drawer.anchoredPosition = Vector2.zero;
            drawer.sizeDelta = new Vector2(440f, 0f);
            var drawerEdge = CreateSolidRect("DrawerGoldEdge", drawer, ChampagneGold, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            drawerEdge.anchorMin = new Vector2(1f, 0f);
            drawerEdge.anchorMax = new Vector2(1f, 1f);
            drawerEdge.sizeDelta = new Vector2(2f, 0f);

            var pPortWrap = CreateRect("PausePortraitWrap", drawer, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -104f), new Vector2(82f, 82f));
            pPortWrap.pivot = new Vector2(0.5f, 0.5f);
            flow.pauseHeroPortraitImg = CreateMaskedPortrait(pPortWrap, circleFill, xiaPort, 74f);
            CreateImageRect("PausePortRing", pPortWrap, ringSpr, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f), sliced: false).pivot = new Vector2(0.5f, 0.5f);

            flow.pauseHeroNameText = CreateGoldDisplayText("PauseHeroName", drawer, displayFont, 30, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(142f, -72f), new Vector2(260f, 38f));
            flow.pauseHeroNameText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.pauseLocationText = CreatePlainText("PauseLocation", drawer, uiFont, 18, TextAnchor.MiddleLeft, ChampagneGold,
                new Vector2(0f, 1f), new Vector2(142f, -114f), new Vector2(260f, 26f));
            flow.pauseLocationText.rectTransform.pivot = new Vector2(0f, 1f);

            CreateSolidRect("DrawerHeaderRule", drawer, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(364f, 1.5f));
            flow.pauseTitleText = CreatePlainText("PauseTitle", drawer, uiFont, 18, TextAnchor.MiddleLeft, MutedLightText,
                new Vector2(0f, 1f), new Vector2(40f, -190f), new Vector2(260f, 26f));
            flow.pauseTitleText.rectTransform.pivot = new Vector2(0f, 1f);

            flow.resumeButton = CreateIvoryPillButton("BtnResume", drawer, btnIvory, displayFont, "继续游戏", 24,
                new Vector2(0.5f, 1f), new Vector2(0f, -264f), new Vector2(356f, 58f), out flow.resumeBtnText);
            flow.pauseSaveButton = CreateSlatePillButton("BtnPauseSaves", drawer, btnSlate, displayFont, "存档", 23, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(356f, 54f), out flow.pauseSaveBtnText);
            flow.pauseSettingsButton = CreateSlatePillButton("BtnPauseSettings", drawer, btnSlate, displayFont, "设置", 23, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -412f), new Vector2(356f, 54f), out flow.pauseSettingsBtnText);
            flow.pauseRestartButton = CreateSlatePillButton("BtnPauseRestart", drawer, btnSlate, displayFont, "重玩第一章", 23, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -484f), new Vector2(356f, 54f), out flow.pauseRestartBtnText);
            flow.pauseNoticeButton = CreateSlatePillButton("BtnPauseNotice", drawer, btnSlate, displayFont, "公告 / 更新", 23, ChampagneGold,
                new Vector2(0.5f, 1f), new Vector2(0f, -556f), new Vector2(356f, 54f), out flow.pauseNoticeBtnText);

            flow.pauseBacklogButton = CreateSlatePillButton("BtnPauseBacklog", drawer, btnSlate, displayFont, "剧情回顾", 23, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -628f), new Vector2(356f, 54f), out flow.pauseBacklogBtnText);
            flow.pauseQuitButton = CreateSlatePillButton("BtnPauseQuit", drawer, btnSlate, displayFont, "退出游戏", 22, CoralDangerText,
                new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(356f, 52f), out flow.pauseQuitBtnText);
            pausePnl.gameObject.SetActive(false);

            // --- 4C. Settings Modal (5 rows — voice row restored for Japanese voice acting) ---
            var setBackdrop = CreateModalBackdrop("SettingsOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.68f));
            flow.settingsPanel = setBackdrop.gameObject;
            var setBox = CreateImageRect("SettingsBox", setBackdrop, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 630f), sliced: true);
            setBox.pivot = new Vector2(0.5f, 0.5f);

            AddIcon(setBox, "SettingsStar", starDiamond, new Vector2(22f, 22f), new Vector2(-362f, 271f), ChampagneGold);
            flow.settingsTitleText = CreateGoldDisplayText("SettingsTitle", setBox, displayFont, 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(68f, -22f), new Vector2(460f, 46f));
            flow.settingsTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.settingsCloseButton = CreateCloseButton("BtnSettingsClose", setBox, circleRing, iconClose, new Vector2(-42f, -44f));
            CreateSolidRect("SettingsRule", setBox, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(736f, 1.5f));

            flow.bgmVolButton = CreateSettingRow("RowBgm", setBox, panelCard, barTrack, barFill, btnIvory, uiFont, displayFont,
                "背景音乐", "100%", 161f, hasBar: true, out flow.bgmVolFillImg, out flow.bgmVolBtnText);
            flow.sfxVolButton = CreateSettingRow("RowSfx", setBox, panelCard, barTrack, barFill, btnIvory, uiFont, displayFont,
                "游戏音效", "100%", 71f, hasBar: true, out flow.sfxVolFillImg, out flow.sfxVolBtnText);
            flow.voiceVolButton = CreateSettingRow("RowVoice", setBox, panelCard, barTrack, barFill, btnIvory, uiFont, displayFont,
                "角色语音", "100%", -19f, hasBar: true, out flow.voiceVolFillImg, out flow.voiceVolBtnText);
            flow.displayModeButton = CreateSettingRow("RowDisplay", setBox, panelCard, barTrack, barFill, btnIvory, uiFont, displayFont,
                "显示模式", "全屏", -109f, hasBar: false, out _, out flow.displayModeBtnText);
            flow.settingsTouchButton = CreateSettingRow("RowTouch", setBox, panelCard, barTrack, barFill, btnIvory, uiFont, displayFont,
                "触屏按键", "关闭", -199f, hasBar: false, out _, out flow.settingsTouchBtnText);

            flow.settingsBackButton = CreateSlatePillButton("BtnSettingsBack", setBox, btnSlate, displayFont, "返回", 22, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(220f, 48f), out flow.settingsBackBtnText);
            setBackdrop.gameObject.SetActive(false);

            // --- 4D. 3-Slot Save/Load Modal ---
            var savBackdrop = CreateModalBackdrop("SaveSlotsOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.68f));
            flow.saveSlotsPanel = savBackdrop.gameObject;
            var savBox = CreateImageRect("SaveSlotsBox", savBackdrop, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 560f), sliced: true);
            savBox.pivot = new Vector2(0.5f, 0.5f);

            AddIcon(savBox, "SavesStar", starDiamond, new Vector2(22f, 22f), new Vector2(-442f, 236f), ChampagneGold);
            flow.saveSlotsTitleText = CreateGoldDisplayText("SaveSlotsTitle", savBox, displayFont, 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(68f, -22f), new Vector2(560f, 46f));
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
                var bTxt = CreateGoldDisplayText("IdxNum", badge, displayFont, 23, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 40f));
                bTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                bTxt.text = $"0{i + 1}";

                var sumTxt = CreateIvoryText($"SlotSummary_{i}", row, uiFont, 21, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(98f, 0f), new Vector2(440f, 68f));
                sumTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
                sumTxt.lineSpacing = 1.30f;
                flow.slotSummaryTexts[i] = sumTxt;

                flow.slotSaveButtons[i] = CreateIvoryPillButton($"BtnSlotSave_{i}", row, btnIvory, displayFont, "保存", 20,
                    new Vector2(1f, 0.5f), new Vector2(-286f, 0f), new Vector2(102f, 44f), out flow.slotSaveBtnTexts[i]);
                flow.slotLoadButtons[i] = CreateSlatePillButton($"BtnSlotLoad_{i}", row, btnSlate, displayFont, "读取", 20, AstralCyan,
                    new Vector2(1f, 0.5f), new Vector2(-174f, 0f), new Vector2(102f, 44f), out flow.slotLoadBtnTexts[i]);
                flow.slotDelButtons[i] = CreateSlatePillButton($"BtnSlotDel_{i}", row, btnSlate, displayFont, "删除", 20, CoralDangerText,
                    new Vector2(1f, 0.5f), new Vector2(-66f, 0f), new Vector2(94f, 44f), out flow.slotDelBtnTexts[i]);
            }

            flow.saveSlotsBackButton = CreateSlatePillButton("BtnSaveSlotsBack", savBox, btnSlate, displayFont, "返回", 22, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(220f, 48f), out flow.saveSlotsBackBtnText);
            savBackdrop.gameObject.SetActive(false);

            // --- 4D-1B. V30 Update Announcement & Hot-Update Modal ---
            var notBackdrop = CreateModalBackdrop("UpdateNoticeOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.70f));
            flow.updateNoticePanel = notBackdrop.gameObject;
            var notBox = CreateImageRect("NoticeBox", notBackdrop, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 680f), sliced: true);
            notBox.pivot = new Vector2(0.5f, 0.5f);

            AddIcon(notBox, "NoticeStar", starDiamond, new Vector2(22f, 22f), new Vector2(-462f, 296f), ChampagneGold);
            flow.noticeModalTitleText = CreateGoldDisplayText("NoticeModalTitle", notBox, displayFont, 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(68f, -22f), new Vector2(560f, 46f));
            flow.noticeModalTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.noticeModalTitleText.text = "更新公告与热更新";

            var verPill = CreateImageRect("NoticeVersionPill", notBox, keycapPill, new Color(0.07f, 0.10f, 0.17f, 0.94f),
                new Vector2(1f, 1f), new Vector2(-88f, -26f), new Vector2(170f, 38f), sliced: true);
            verPill.pivot = new Vector2(1f, 1f);
            flow.noticeVersionPillText = CreateGoldDisplayText("NoticeVersionText", verPill, displayFont, 19, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(158f, 28f));
            flow.noticeVersionPillText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.noticeVersionPillText.text = "v0.03 · r3";

            flow.noticeCloseButton = CreateCloseButton("BtnNoticeClose", notBox, circleRing, iconClose, new Vector2(-42f, -44f));
            CreateSolidRect("NoticeRule", notBox, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(936f, 1.5f));

            var bodyCard = CreateImageRect("NoticeBodyCard", notBox, panelCard, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 52f), new Vector2(936f, 388f), sliced: true);
            bodyCard.pivot = new Vector2(0.5f, 0.5f);

            flow.noticeHeadingText = CreateGoldDisplayText("NoticeHeading", bodyCard, displayFont, 25, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(30f, -18f), new Vector2(680f, 38f));
            flow.noticeHeadingText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.noticeDateText = CreatePlainText("NoticeDate", bodyCard, uiFont, 18, TextAnchor.MiddleRight, MutedLightText,
                new Vector2(1f, 1f), new Vector2(-30f, -22f), new Vector2(180f, 30f));
            flow.noticeDateText.rectTransform.pivot = new Vector2(1f, 1f);
            CreateSolidRect("NoticeBodyRule", bodyCard, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(876f, 1f));

            flow.noticeBodyText = CreateIvoryText("NoticeBodyText", bodyCard, uiFont, 19, TextAnchor.UpperLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(876f, 294f));
            flow.noticeBodyText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.noticeBodyText.lineSpacing = 1.28f;
            flow.noticeBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            flow.noticeBodyText.verticalOverflow = VerticalWrapMode.Truncate;
            flow.noticeBodyText.supportRichText = true;
            flow.noticeBodyText.resizeTextForBestFit = false;
            flow.noticeBodyText.fontSize = 18;
            // Remove line-breaking glitch: set alignment + explicit best fit disabled so Unity wraps cleanly!

            var statusCard = CreateImageRect("NoticeStatusCard", notBox, panelCard, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -198f), new Vector2(936f, 84f), sliced: true);
            statusCard.pivot = new Vector2(0.5f, 0.5f);
            flow.noticeStatusText = CreateIvoryText("NoticeStatusText", statusCard, uiFont, 19, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(28f, -14f), new Vector2(880f, 30f));
            flow.noticeStatusText.rectTransform.pivot = new Vector2(0f, 1f);
            var progTrack = CreateImageRect("NoticeProgressTrack", statusCard, barTrack, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(880f, 14f), sliced: true);
            progTrack.pivot = new Vector2(0.5f, 0.5f);
            flow.noticeProgressFillImg = CreateFillBar("NoticeProgressFill", progTrack, barFill, AstralCyan, 872f, 8f);
            flow.noticeProgressFillImg.fillAmount = 0f;

            flow.noticeCheckButton = CreateSlatePillButton("BtnNoticeCheck", notBox, btnSlate, displayFont, "检查更新", 22, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(-250f, 46f), new Vector2(216f, 48f), out flow.noticeCheckBtnText);
            flow.noticePrimaryActionButton = CreateIvoryPillButton("BtnNoticePrimaryAction", notBox, btnIvory, displayFont, "下载并应用热更", 22,
                new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(246f, 50f), out flow.noticePrimaryActionBtnText);
            flow.noticePrimaryActionButton.gameObject.SetActive(false);
            flow.noticeBackButton = CreateSlatePillButton("BtnNoticeBack", notBox, btnSlate, displayFont, "返回", 22, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(250f, 46f), new Vector2(216f, 48f), out flow.noticeBackBtnText);
            notBackdrop.gameObject.SetActive(false);

            // --- 4D-2. V28 Frosted Glass Shop Modal (showcasing full-body gacha tachie!) ---
            var shopBackdrop = CreateModalBackdrop("ShopOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.68f));
            flow.shopPanel = shopBackdrop.gameObject;
            var shopBox = CreateImageRect("ShopBox", shopBackdrop, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 560f), sliced: true);
            shopBox.pivot = new Vector2(0.5f, 0.5f);

            AddIcon(shopBox, "ShopTitleStar", starDiamond, new Vector2(22f, 22f), new Vector2(-412f, 236f), ChampagneGold);
            flow.shopTitleText = CreateGoldDisplayText("ShopTitle", shopBox, displayFont, 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(68f, -22f), new Vector2(360f, 46f));
            flow.shopTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.shopTitleText.text = "商城";

            var shopCryPill = CreateImageRect("ShopCrystalPill", shopBox, keycapPill, new Color(0.07f, 0.10f, 0.17f, 0.94f),
                new Vector2(1f, 1f), new Vector2(-88f, -24f), new Vector2(158f, 40f), sliced: true);
            shopCryPill.pivot = new Vector2(1f, 1f);
            AddIcon(shopCryPill, "ShopCryIcon", iconCrystal, new Vector2(26f, 26f), new Vector2(-50f, 0f), Color.white);
            flow.shopCrystalBalanceText = CreateGoldDisplayText("ShopCrystalBalance", shopCryPill, displayFont, 22, TextAnchor.MiddleRight,
                new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(96f, 30f));
            flow.shopCrystalBalanceText.rectTransform.pivot = new Vector2(1f, 0.5f);
            flow.shopCrystalBalanceText.text = "0";

            flow.shopCloseButton = CreateCloseButton("BtnShopClose", shopBox, circleRing, iconClose, new Vector2(-42f, -44f));
            CreateSolidRect("ShopRule", shopBox, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(836f, 1.5f));

            var itemCard = CreateImageRect("ShopCard_XiaWind", shopBox, panelCard, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(836f, 276f), sliced: true);
            itemCard.pivot = new Vector2(0.5f, 0.5f);

            var shopTachieBg = CreateSolidRect("ShopTachieFrame", itemCard, new Color(0.04f, 0.06f, 0.11f, 0.98f),
                new Vector2(0f, 0.5f), new Vector2(114f, 0f), new Vector2(186f, 246f));
            var shopTachieRt = CreateImageRect("ShopTachieImg", shopTachieBg, tachieXiaWind, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 240f), sliced: false);
            shopTachieRt.pivot = new Vector2(0.5f, 0.5f);
            shopTachieRt.GetComponent<Image>().preserveAspect = true;

            flow.shopItemNameText = CreateGoldDisplayText("ItemXiaWindName", itemCard, displayFont, 32, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(236f, 54f), new Vector2(360f, 44f));
            flow.shopItemNameText.rectTransform.pivot = new Vector2(0f, 0.5f);
            flow.shopItemNameText.text = "夏威松 · 风";

            flow.shopItemDescText = CreateIvoryText("ItemXiaWindDesc", itemCard, uiFont, 20, TextAnchor.UpperLeft,
                new Vector2(0f, 0.5f), new Vector2(236f, 18f), new Vector2(364f, 92f));
            flow.shopItemDescText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.shopItemDescText.lineSpacing = 1.32f;
            flow.shopItemDescText.text = "远程风魔法普攻 · [E] 聚怪旋涡；所有风系伤害附加全队 +25% 增伤。";

            flow.shopBuyButton = CreateIvoryPillButton("BtnBuyXiaWind", itemCard, btnIvory, displayFont, "100 魔晶 购买", 20,
                new Vector2(1f, 0.5f), new Vector2(-118f, -12f), new Vector2(194f, 52f), out flow.shopBuyBtnText);

            flow.shopBackButton = CreateSlatePillButton("BtnShopBack", shopBox, btnSlate, displayFont, "返回", 22, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(220f, 48f), out flow.shopBackBtnText);
            shopBackdrop.gameObject.SetActive(false);

            // --- 4D-3. V28 Frosted Glass Party Setup (配队) Modal — 3 Slots & 4 Full-Body Tachies! ---
            flow.formTachieSprites = new Sprite[]
            {
                null,
                tachieLuoClassic,
                tachieXiaClassic, // opening slot display only; classic is never a selectable card
                tachieXiaWind,
                tachieZhuoNinja
            };
            var teamBackdrop = CreateModalBackdrop("TeamOverlay", canvasGo.transform, new Color(0.03f, 0.04f, 0.08f, 0.72f));
            flow.teamPanel = teamBackdrop.gameObject;
            var teamBox = CreateImageRect("TeamBox", teamBackdrop, panelGlass, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300f, 792f), sliced: true);
            teamBox.pivot = new Vector2(0.5f, 0.5f);

            AddIcon(teamBox, "TeamTitleStar", starDiamond, new Vector2(22f, 22f), new Vector2(-602f, 354f), ChampagneGold);
            flow.teamTitleText = CreateGoldDisplayText("TeamTitle", teamBox, displayFont, 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(68f, -20f), new Vector2(240f, 46f));
            flow.teamTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.teamTitleText.text = "配队";
            flow.teamSubtitleText = CreatePlainText("TeamSubtitle", teamBox, uiFont, 19, TextAnchor.MiddleLeft, MutedLightText,
                new Vector2(0f, 1f), new Vector2(212f, -28f), new Vector2(560f, 32f));
            flow.teamSubtitleText.rectTransform.pivot = new Vector2(0f, 1f);
            flow.teamSubtitleText.text = "3 个上阵位置 · 同名角色只能上阵一个";
            flow.teamCloseButton = CreateCloseButton("BtnTeamClose", teamBox, circleRing, iconClose, new Vector2(-42f, -42f));
            CreateSolidRect("TeamRule", teamBox, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(1212f, 1.5f));

            flow.teamErrorText = CreatePlainText("TeamErrorText", teamBox, displayFont, 20, TextAnchor.MiddleCenter, CoralDangerText,
                new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(960f, 30f));
            flow.teamErrorText.rectTransform.pivot = new Vector2(0.5f, 1f);
            flow.teamErrorText.text = "";

            // Top Row: 3 Deployed Slots
            flow.teamSlotTachies = new Image[3];
            flow.teamSlotBorders = new Image[3];
            flow.teamSlotHeaderTexts = new Text[3];
            flow.teamSlotNameTexts = new Text[3];
            flow.teamSlotSelectButtons = new Button[3];
            flow.teamSlotRemoveButtons = new Button[3];
            flow.teamSlotRemoveTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float sx = (i - 1) * 408f;
                var slotCard = CreateImageRect($"TeamSlot_{i}", teamBox, panelCard, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(sx, 158f), new Vector2(382f, 224f), sliced: true);
                slotCard.pivot = new Vector2(0.5f, 0.5f);
                var sImg = slotCard.GetComponent<Image>();
                sImg.raycastTarget = true;
                var sBtn = slotCard.gameObject.AddComponent<Button>();
                sBtn.targetGraphic = sImg;
                flow.teamSlotBorders[i] = sImg;
                flow.teamSlotSelectButtons[i] = sBtn;

                var tacFrame = CreateSolidRect("SlotTachieBg", slotCard, new Color(0.03f, 0.05f, 0.09f, 0.96f),
                    new Vector2(0f, 0.5f), new Vector2(88f, 0f), new Vector2(148f, 196f));
                var tacImgRt = CreateImageRect("SlotTachie", tacFrame, null, Color.white,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(144f, 192f), sliced: false);
                tacImgRt.pivot = new Vector2(0.5f, 0.5f);
                var tacImg = tacImgRt.GetComponent<Image>();
                tacImg.preserveAspect = true;
                flow.teamSlotTachies[i] = tacImg;

                flow.teamSlotHeaderTexts[i] = CreatePlainText("SlotHeader", slotCard, displayFont, 17, TextAnchor.MiddleLeft, ChampagneGold,
                    new Vector2(0f, 1f), new Vector2(178f, -26f), new Vector2(180f, 26f));
                flow.teamSlotHeaderTexts[i].rectTransform.pivot = new Vector2(0f, 1f);
                flow.teamSlotHeaderTexts[i].text = $"位置 {i + 1}";

                flow.teamSlotNameTexts[i] = CreateGoldDisplayText("SlotName", slotCard, displayFont, 24, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(178f, 18f), new Vector2(190f, 38f));
                flow.teamSlotNameTexts[i].rectTransform.pivot = new Vector2(0f, 0.5f);

                flow.teamSlotRemoveButtons[i] = CreateSlatePillButton($"BtnSlotRemove_{i}", slotCard, btnSlate, displayFont, "下阵", 18, CoralDangerText,
                    new Vector2(0f, 0f), new Vector2(246f, 44f), new Vector2(124f, 38f), out flow.teamSlotRemoveTexts[i]);
            }

            CreateSolidRect("TeamMidRule", teamBox, SoftGoldLine, new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(1212f, 1.5f));

            // Bottom Row: 3 Selectable Forms (Luo + Xia Wind + Zhuo; XiaClassic never listed)
            flow.teamFormTachies = new Image[3];
            flow.teamFormBorders = new Image[3];
            flow.teamFormNameTexts = new Text[3];
            flow.teamFormDescTexts = new Text[3];
            flow.teamFormStatusTexts = new Text[3];
            flow.teamFormButtons = new Button[3];
            Sprite[] formTachies4 = { tachieLuoClassic, tachieXiaWind, tachieZhuoNinja };
            for (int i = 0; i < 3; i++)
            {
                float fx = -304f + i * 304f;
                var fCard = CreateImageRect($"TeamFormCard_{i}", teamBox, panelCard, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(fx, -156f), new Vector2(284f, 326f), sliced: true);
                fCard.pivot = new Vector2(0.5f, 0.5f);
                var fImg = fCard.GetComponent<Image>();
                fImg.raycastTarget = true;
                var fBtn = fCard.gameObject.AddComponent<Button>();
                fBtn.targetGraphic = fImg;
                flow.teamFormBorders[i] = fImg;
                flow.teamFormButtons[i] = fBtn;

                var ftBg = CreateSolidRect("FormTachieBg", fCard, new Color(0.03f, 0.05f, 0.09f, 0.96f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(256f, 152f));
                var ftRt = CreateImageRect("FormTachie", ftBg, formTachies4[i], Color.white,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(252f, 148f), sliced: false);
                ftRt.pivot = new Vector2(0.5f, 0.5f);
                var ftImg = ftRt.GetComponent<Image>();
                ftImg.preserveAspect = true;
                flow.teamFormTachies[i] = ftImg;

                flow.teamFormNameTexts[i] = CreateGoldDisplayText("FormName", fCard, displayFont, 21, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0f), new Vector2(0f, 142f), new Vector2(260f, 28f));
                flow.teamFormNameTexts[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);

                flow.teamFormDescTexts[i] = CreateIvoryText("FormDesc", fCard, uiFont, 13, TextAnchor.UpperCenter,
                    new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(266f, 68f));
                flow.teamFormDescTexts[i].rectTransform.pivot = new Vector2(0.5f, 1f);
                flow.teamFormDescTexts[i].lineSpacing = 1.15f;

                flow.teamFormStatusTexts[i] = CreatePlainText("FormStatus", fCard, displayFont, 15, TextAnchor.MiddleCenter, ChampagneGold,
                    new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(248f, 24f));
                flow.teamFormStatusTexts[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }

            flow.teamBackButton = CreateSlatePillButton("BtnTeamBack", teamBox, btnSlate, displayFont, "返回", 22, IvoryText,
                new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(220f, 44f), out flow.teamBackBtnText);
            teamBackdrop.gameObject.SetActive(false);

            // --- 4G. Dedicated Test Build Cheat Drawer (compiled/stripped out in Release!) ---
            var testGo = CreateRect("TestCheatRoot", safeGo.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(240f, 420f));
            testGo.pivot = new Vector2(1f, 1f);
            var testView = testGo.gameObject.AddComponent<TestCheatPanelView>();
            testView.testRoot = testGo.gameObject;
            testView.toggleButton = CreateSlatePillButton("BtnTestToggle", testGo, btnSlate, displayFont, "测试工具 [F1]", 17, ChampagneGold,
                new Vector2(1f, 1f), new Vector2(-84f, -20f), new Vector2(168f, 38f), out testView.toggleBtnText);
            var tDrawer = CreateImageRect("TestCheatDrawer", testGo, panelGlass, Color.white,
                new Vector2(1f, 1f), new Vector2(0f, -46f), new Vector2(236f, 368f), sliced: true);
            tDrawer.pivot = new Vector2(1f, 1f);
            tDrawer.GetComponent<Image>().raycastTarget = true;
            testView.drawerRoot = tDrawer.gameObject;
            testView.jumpPostGateBtn = CreateSlatePillButton("BtnJumpPostGate", tDrawer, btnSlate, displayFont, "跳至进入大门后", 17, AstralCyan,
                new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(204f, 38f), out _);
            testView.jumpShopBtn = CreateSlatePillButton("BtnJumpShop", tDrawer, btnSlate, displayFont, "跳至商城魔晶", 17, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(204f, 38f), out _);
            testView.jumpZhuoTeamBtn = CreateSlatePillButton("BtnJumpZhuo", tDrawer, btnSlate, displayFont, "跳至卓佳滨配队", 17, ChampagneGold,
                new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(204f, 38f), out _);
            testView.addCrystalsBtn = CreateSlatePillButton("BtnAddCry", tDrawer, btnSlate, displayFont, "+500 魔晶", 17, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -178f), new Vector2(204f, 38f), out _);
            testView.killAllBtn = CreateSlatePillButton("BtnKillAll", tDrawer, btnSlate, displayFont, "一键清场", 17, CoralDangerText,
                new Vector2(0.5f, 1f), new Vector2(0f, -226f), new Vector2(204f, 38f), out _);
            testView.healGodBtn = CreateSlatePillButton("BtnHealGod", tDrawer, btnSlate, displayFont, "满血/无敌:关", 17, EmeraldHp,
                new Vector2(0.5f, 1f), new Vector2(0f, -274f), new Vector2(204f, 38f), out testView.healGodBtnText);
            testView.resetCdBtn = CreateSlatePillButton("BtnResetCd", tDrawer, btnSlate, displayFont, "刷新冷却", 17, IvoryText,
                new Vector2(0.5f, 1f), new Vector2(0f, -322f), new Vector2(204f, 38f), out _);
            tDrawer.gameObject.SetActive(false);
            flow.testCheatPanel = testView;

            // --- 4E. Defeat Overlay ---
            var defeatPnl = CreateModalBackdrop("DefeatOverlay", canvasGo.transform, new Color(0.06f, 0.03f, 0.05f, 0.70f));
            flow.defeatPanel = defeatPnl.gameObject;
            var dBand = CreateSolidRect("DefeatBand", defeatPnl, new Color(0.10f, 0.04f, 0.06f, 0.88f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 340f));
            dBand.anchorMin = new Vector2(0f, 0.5f);
            dBand.anchorMax = new Vector2(1f, 0.5f);
            dBand.sizeDelta = new Vector2(0f, 340f);
            CreateSolidRect("DefLineTop", dBand, new Color(0.92f, 0.42f, 0.38f, 0.7f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(760f, 1.5f));
            CreateSolidRect("DefLineBot", dBand, new Color(0.92f, 0.42f, 0.38f, 0.7f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(760f, 1.5f));
            flow.defeatTitleText = CreateIvoryText("DefeatTitle", dBand, displayFont, 54, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 78f), new Vector2(820f, 68f));
            flow.defeatTitleText.color = CoralDangerText;
            flow.defeatTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.respawnBellButton = CreateIvoryPillButton("BtnRespawnBell", dBand, btnIvory, displayFont, "重战当前小关", 23,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(340f, 56f), out flow.respawnBellBtnText);
            flow.defeatRestartButton = CreateSlatePillButton("BtnDefeatRestart", dBand, btnSlate, displayFont, "重玩第一章", 22, IvoryText,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(340f, 50f), out flow.defeatRestartBtnText);
            defeatPnl.gameObject.SetActive(false);

            // --- 4F. Victory Overlay ---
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
            flow.victoryTitleText = CreateGoldDisplayText("VictoryTitle", vBand, displayFont, 52, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(1140f, 70f));
            flow.victoryTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryDescText = CreateIvoryText("VictoryDesc", vBand, uiFont, 25, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(1020f, 96f));
            flow.victoryDescText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryDescText.lineSpacing = 1.34f;
            flow.victoryReplayButton = CreateIvoryPillButton("BtnVictoryReplay", vBand, btnIvory, displayFont, "重玩第一章", 24,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -112f), new Vector2(340f, 58f), out flow.victoryReplayBtnText);
            vicPnl.gameObject.SetActive(false);

            flow.piaomiaoSplash = BuildPiaomiaoSplashOverlay(canvasGo.transform, piaomiaoLogoSpr, softGlowSpr, displayFont);

            var verifier = systemsGo.AddComponent<AutoSmokeVerifier>();
            verifier.flowUi = flow;
            verifier.touchView = touchCtrl;
        }

        private static PiaomiaoSplashView BuildPiaomiaoSplashOverlay(Transform canvasTransform,
            Sprite logoSpr, Sprite softGlowSpr, Font displayFont)
        {
            var root = CreateRect("PiaomiaoSplashOverlay", canvasTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cgRoot = root.gameObject.AddComponent<CanvasGroup>();
            cgRoot.alpha = 1f;
            cgRoot.blocksRaycasts = true;
            cgRoot.interactable = true;

            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.03f, 0.06f, 1f);
            bg.raycastTarget = true;

            var skipBtn = root.gameObject.AddComponent<Button>();
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.targetGraphic = bg;

            var glowRt = CreateImageRect("SplashAmbientGlow", root, softGlowSpr, new Color(0.45f, 0.78f, 0.96f, 0.28f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(1280f, 620f), sliced: false);
            glowRt.pivot = new Vector2(0.5f, 0.5f);
            var glowImg = glowRt.GetComponent<Image>();

            var logoHolder = CreateRect("SplashLogoHolder", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 477f));
            logoHolder.pivot = new Vector2(0.5f, 0.5f);
            var logoCg = logoHolder.gameObject.AddComponent<CanvasGroup>();
            logoCg.alpha = 0f;

            var logoImgRt = CreateImageRect("PiaomiaoLogoImage", logoHolder, logoSpr, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 477f), sliced: false);
            logoImgRt.pivot = new Vector2(0.5f, 0.5f);
            logoImgRt.GetComponent<Image>().preserveAspect = true;

            var hintTxt = CreateIvoryText("SplashSkipHint", root, displayFont, 20, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(420f, 34f));
            hintTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            hintTxt.text = "点击 / 空格 跳过";
            hintTxt.color = new Color(0.92f, 0.86f, 0.70f, 0f);

            var view = root.gameObject.AddComponent<PiaomiaoSplashView>();
            view.overlayRoot = root.gameObject;
            view.rootCanvasGroup = cgRoot;
            view.logoCanvasGroup = logoCg;
            view.logoRect = logoHolder;
            view.ambientGlowImg = glowImg;
            view.skipOverlayButton = skipBtn;
            view.skipHintText = hintTxt;
            return view;
        }

        private static OpeningCutsceneView BuildOpeningCutsceneOverlay(Transform canvasTransform, Font uiFont, Font displayFont,
            Sprite btnSlate, Sprite gradLeft, Sprite gradBottom, Sprite circleFill, Sprite ringSpr, Sprite starDiamond,
            Sprite luoPort, Sprite xiaPort, Sprite tricksterPort, Sprite guardPort, Sprite wuPort, GameObject hudRootObj,
            MobileUiAdapter mobAdapter)
        {
            var root = CreateRect("OpeningCutsceneOverlay", canvasTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.gameObject.AddComponent<RectMask2D>();
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.03f, 0.06f, 1f);
            bg.raycastTarget = true;

            var shakeRoot = CreateRect("PanelShakeRoot", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cgRt = CreateRect("CgImage", shakeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cgImg = cgRt.gameObject.AddComponent<Image>();
            cgImg.color = Color.white;
            cgImg.preserveAspect = false;
            cgImg.raycastTarget = false;
            var cgFitter = cgRt.gameObject.AddComponent<AspectRatioFitter>();
            cgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cgFitter.aspectRatio = 16f / 9f;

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

            var advRt = CreateRect("AdvanceClickArea", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var advImg = advRt.gameObject.AddComponent<Image>();
            advImg.color = new Color(0f, 0f, 0f, 0f);
            advImg.raycastTarget = true;
            var advBtn = advRt.gameObject.AddComponent<Button>();
            advBtn.transition = Selectable.Transition.None;

            var cutSafe = new GameObject("CutsceneSafeHud", typeof(RectTransform));
            cutSafe.transform.SetParent(root, false);
            var cutSafeFitter = cutSafe.AddComponent<SafeAreaFitter>();
            cutSafeFitter.minHorizontalInsetPx = 28f;
            cutSafeFitter.minVerticalInsetPx = 16f;

            var actRibbon = CreateImageRect("ActBadge", cutSafe.transform, gradLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, -24f), new Vector2(400f, 48f), sliced: false);
            actRibbon.pivot = new Vector2(0f, 1f);
            AddIcon(actRibbon, "ActStar", starDiamond, new Vector2(18f, 18f), new Vector2(-164f, 0f), ChampagneGold);
            var actTxt = CreateGoldDisplayText("ActBadgeText", actRibbon, displayFont, 22, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(320f, 36f));
            actTxt.rectTransform.pivot = new Vector2(0f, 0.5f);

            var progTxt = CreateIvoryText("PanelProgress", cutSafe.transform, uiFont, 18, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(416f, -30f), new Vector2(120f, 30f));
            progTxt.rectTransform.pivot = new Vector2(0f, 1f);
            progTxt.gameObject.SetActive(false);

            var skipBtn = CreateSlatePillButton("BtnSkipCutscene", cutSafe.transform, btnSlate, displayFont, "跳过剧情 >>", 20, IvoryText,
                new Vector2(1f, 1f), new Vector2(-108f, -44f), new Vector2(168f, 44f), out Text skipTxt);

            var scrim = CreateImageRect("CutsceneDialogueBox", root, gradBottom, Color.white,
                Vector2.zero, Vector2.zero, new Vector2(0f, 272f), sliced: false);
            scrim.anchorMin = new Vector2(0f, 0f);
            scrim.anchorMax = new Vector2(1f, 0f);
            scrim.pivot = new Vector2(0.5f, 0f);
            scrim.anchoredPosition = Vector2.zero;
            scrim.sizeDelta = new Vector2(0f, 272f);

            var content = CreateRect("CutsceneContent", scrim, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1180f, 148f));
            content.pivot = new Vector2(0.5f, 0f);

            var spkFrame = CreateRect("SpeakerFrameRoot", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -60f), new Vector2(108f, 108f));
            spkFrame.pivot = new Vector2(0.5f, 0.5f);
            var spkImg = CreateMaskedPortrait(spkFrame, circleFill, luoPort, 98f);
            CreateImageRect("SpeakerRing", spkFrame, ringSpr, ChampagneGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(108f, 108f), sliced: false).pivot = new Vector2(0.5f, 0.5f);

            var spkName = CreateGoldDisplayText("SpeakerName", content, displayFont, 29, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(140f, 0f), new Vector2(900f, 36f));
            spkName.rectTransform.pivot = new Vector2(0f, 1f);

            var rule = CreateSolidRect("CutRule", content, SoftGoldLine, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1180f, 1.5f));
            rule.pivot = new Vector2(0.5f, 1f);

            var bodyTxt = CreateIvoryText("CutsceneBody", content, uiFont, 26, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(140f, -50f), new Vector2(1040f, 84f));
            bodyTxt.rectTransform.pivot = new Vector2(0f, 1f);
            bodyTxt.lineSpacing = 1.34f;

            var cStar = AddIcon(content, "ContinueStar", starDiamond, new Vector2(16f, 16f), new Vector2(448f, -62f), ChampagneGold);
            var nextTxt = CreateIvoryText("ContinuePrompt", content, displayFont, 17, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(204f, 24f));
            nextTxt.rectTransform.pivot = new Vector2(1f, 0f);
            nextTxt.color = ChampagneGold;

            var view = root.gameObject.AddComponent<OpeningCutsceneView>();
            view.overlayRoot = root.gameObject;
            view.hudRootToHide = hudRootObj;
            view.panelShakeRoot = shakeRoot;
            view.cgImage = cgImg;
            view.cgAspectFitter = cgFitter;
            if (mobAdapter != null)
            {
                mobAdapter.cutsceneScrimRt = scrim;
                mobAdapter.cutsceneContentRt = content;
                mobAdapter.cutsceneBodyRt = bodyTxt.rectTransform;
            }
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
            view.wuShuruiPortrait = wuPort;
            view.cgPanels = new[]
            {
                Load("Assets/_Game/Art/Cutscenes/cg_01_bus_isekai.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_02_loop_deaths.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_03_return_home.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_04_genshin_home.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_05_transform_glitch.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_06_hegang_gate.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_07_wu_taunt.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_08_wu_confront.png"),
                Load("Assets/_Game/Art/Cutscenes/cg_09_wu_flee_taunt.png")
            };

            root.gameObject.SetActive(false);
            return view;
        }

        // =========================================================================
        // Stylized Typography Helpers (GoldDisplay / IvoryUi / EngravedPill)
        // =========================================================================
        private static Text CreateGoldDisplayText(string name, Transform parent, Font font, int fontSize, TextAnchor align,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var txt = CreatePlainText(name, parent, font, fontSize, align, Color.white, anchor, pos, size);
            var grad = txt.gameObject.AddComponent<HoyoTextStyle>();
            grad.topColor = GoldGradTop;
            grad.bottomColor = GoldGradBot;
            grad.perGlyphGradient = true;

            var ol = txt.gameObject.AddComponent<Outline>();
            ol.effectColor = GoldOutlineColor;
            ol.effectDistance = new Vector2(1.0f, -1.0f);

            var sh = txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = SoftShadowColor;
            sh.effectDistance = new Vector2(0f, -2.2f);
            return txt;
        }

        private static Text CreateIvoryText(string name, Transform parent, Font font, int fontSize, TextAnchor align,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var txt = CreatePlainText(name, parent, font, fontSize, align, IvoryText, anchor, pos, size);
            var grad = txt.gameObject.AddComponent<HoyoTextStyle>();
            grad.topColor = IvoryGradTop;
            grad.bottomColor = IvoryGradBot;
            grad.perGlyphGradient = true;

            var sh = txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = SoftShadowColor;
            sh.effectDistance = new Vector2(0f, -1.8f);
            return txt;
        }

        private static Text CreatePlainText(string name, Transform parent, Font font, int fontSize, TextAnchor align,
            Color color, Vector2 anchor, Vector2 pos, Vector2 size)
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
            return txt;
        }

        private static Button CreateIvoryPillButton(string name, Transform parent, Sprite pillSpr, Font font, string label,
            int fontSize, Vector2 anchor, Vector2 pos, Vector2 size, out Text labelOut)
        {
            var btn = CreatePillBase(name, parent, pillSpr, anchor, pos, size, out RectTransform rt);
            labelOut = CreatePlainText("Label", rt, font, fontSize, TextAnchor.MiddleCenter, DarkInkText,
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(20f, 6f));
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            var press = labelOut.gameObject.AddComponent<Shadow>();
            press.effectColor = new Color(1f, 0.99f, 0.96f, 0.55f);
            press.effectDistance = new Vector2(0f, -1f);
            return btn;
        }

        private static Button CreateSlatePillButton(string name, Transform parent, Sprite pillSpr, Font font, string label,
            int fontSize, Color textColor, Vector2 anchor, Vector2 pos, Vector2 size, out Text labelOut)
        {
            var btn = CreatePillBase(name, parent, pillSpr, anchor, pos, size, out RectTransform rt);
            labelOut = CreatePlainText("Label", rt, font, fontSize, TextAnchor.MiddleCenter, textColor,
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(20f, 6f));
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            var grad = labelOut.gameObject.AddComponent<HoyoTextStyle>();
            grad.topColor = Color.white;
            grad.bottomColor = new Color(0.90f, 0.86f, 0.78f, 1f);
            grad.perGlyphGradient = true;
            var sh = labelOut.gameObject.AddComponent<Shadow>();
            sh.effectColor = SoftShadowColor;
            sh.effectDistance = new Vector2(0f, -1.4f);
            return btn;
        }

        private static Button CreatePillBase(string name, Transform parent, Sprite pillSpr,
            Vector2 anchor, Vector2 pos, Vector2 size, out RectTransform rt)
        {
            rt = CreateRect(name, parent, anchor, anchor, pos, size);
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
            return btn;
        }

        // =========================================================================
        // Layout & Medallion Helpers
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
            var txt = CreatePlainText("Lbl", rt, font, 12, TextAnchor.MiddleCenter, IvoryText,
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(6f, 2f));
            txt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            txt.text = keyLabel;
            return rt;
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
            Sprite pillSpr, Font uiFont, Font displayFont, string leftLabel, string initialValue, float rowY, bool hasBar,
            out Image barFillOut, out Text pillTextOut)
        {
            var row = CreateImageRect(name, parent, cardSpr, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, rowY), new Vector2(736f, 72f), sliced: true);
            row.pivot = new Vector2(0.5f, 0.5f);

            var lbl = CreateIvoryText("RowLabel", row, uiFont, 23, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(190f, 40f));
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

            return CreateIvoryPillButton($"Btn_{name}", row, pillSpr, displayFont, initialValue, 21,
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

            labelOut = CreateIvoryText("Label", rt, font, Mathf.RoundToInt(Mathf.Clamp(diameterPx * 0.145f, 16f, 21f)),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -diameterPx * 0.25f), new Vector2(diameterPx - 14f, 24f));
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            return pad;
        }
    }
}
