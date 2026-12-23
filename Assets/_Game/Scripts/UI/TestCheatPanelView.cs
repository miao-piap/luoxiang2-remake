using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// V28 Dedicated Test Build Cheat & Stage Jump Panel.
    /// Cheat behaviour is compiled only for Editor/Development/test builds;
    /// ReleaseStripProcessor removes this panel from clean release scenes.
    /// </summary>
    public sealed class TestCheatPanelView : MonoBehaviour
    {
        public GameObject testRoot;
        public GameObject drawerRoot;
        public Button toggleButton;
        public Text toggleBtnText;
        public Button jumpPostGateBtn;
        public Button jumpShopBtn;
        public Button jumpZhuoTeamBtn;
        public Button addCrystalsBtn;
        public Button killAllBtn;
        public Button healGodBtn;
        public Text healGodBtnText;
        public Button resetCdBtn;

        public bool IsDrawerOpen => drawerRoot != null && drawerRoot.activeSelf;

        private void Awake()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
            if (testRoot != null) testRoot.SetActive(true);
            if (drawerRoot != null) drawerRoot.SetActive(false);
            WireButtons();
#else
            if (testRoot != null) testRoot.SetActive(false);
            Destroy(gameObject);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
        private void WireButtons()
        {
            toggleButton?.onClick.AddListener(ToggleDrawer);
            jumpPostGateBtn?.onClick.AddListener(() =>
            {
                CloseSubModalsForJump();
                Chapter1StageDirector.Instance?.DebugJumpToPostGate();
                SetDrawerOpen(false);
            });
            jumpShopBtn?.onClick.AddListener(() =>
            {
                CloseSubModalsForJump();
                Chapter1StageDirector.Instance?.DebugJumpToShopTutorial();
                SetDrawerOpen(false);
            });
            jumpZhuoTeamBtn?.onClick.AddListener(() =>
            {
                CloseSubModalsForJump();
                Chapter1StageDirector.Instance?.DebugJumpToZhuoTeamTutorial();
                SetDrawerOpen(false);
            });
            addCrystalsBtn?.onClick.AddListener(() =>
            {
                HeroPartyDirector.Instance?.AddMagicCrystals(500);
                HeroPartyDirector.Instance?.UnlockShop();
                AudioDirector.Instance?.Play(SfxId.UiConfirm);
            });
            killAllBtn?.onClick.AddListener(() =>
            {
                Chapter1StageDirector.Instance?.DebugKillAllActiveEnemies();
                AudioDirector.Instance?.Play(SfxId.EnemyDown);
            });
            healGodBtn?.onClick.AddListener(() =>
            {
                var p = HeroPartyDirector.Instance;
                if (p != null)
                {
                    p.IsGodMode = !p.IsGodMode;
                    p.FullHealAllHeroes();
                    if (healGodBtnText != null)
                        healGodBtnText.text = p.IsGodMode ? "满血/无敌:开" : "满血/无敌:关";
                }
                AudioDirector.Instance?.Play(SfxId.UiConfirm);
            });
            resetCdBtn?.onClick.AddListener(() =>
            {
                HeroPartyDirector.Instance?.ResetAllCooldowns();
                AudioDirector.Instance?.Play(SfxId.UiConfirm);
            });
        }

        private void CloseSubModalsForJump()
        {
            var flow = GameFlowUiController.Instance;
            if (flow == null) return;
            flow.PrepareForDebugJump();
        }

        public void ToggleDrawer()
        {
            SetDrawerOpen(!IsDrawerOpen);
        }

        public void SetDrawerOpen(bool open)
        {
            if (drawerRoot != null) drawerRoot.SetActive(open);
            if (open) InputIntentSource.Instance?.SetCursorRevealed(true);
        }

        private void Update()
        {
            if (InputIntentSource.Instance != null && InputIntentSource.Instance.TestTogglePressed)
                ToggleDrawer();
        }
#endif
    }
}
