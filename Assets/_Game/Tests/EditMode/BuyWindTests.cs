using Luo2.Core;
using Luo2.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Luo2.Tests.EditMode
{
    // v19 EditMode tests: buy Xia wind magic, then manually deploy.
    // Pure logic on a bare HeroPartyDirector; no scene, no save file access.
    // Not covered: full-party rejection. Only three selectable forms exist
    // (LuoClassic / XiaWind / ZhuoNinja) for three slots, so a full party
    // has no undeployed selectable form left to click; the branch cannot
    // be triggered without changing business code or faking state.
    public sealed class BuyWindTests
    {
        private GameObject _go;
        private HeroPartyDirector _party;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("PartyUnderTest");
            _party = _go.AddComponent<HeroPartyDirector>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void BuyWithEnoughCrystals_Deducts100UnlocksNotDeployed()
        {
            _party.AddMagicCrystals(150);
            Assert.IsTrue(_party.TryPurchaseXiaWind());
            Assert.AreEqual(50, _party.MagicCrystals);
            Assert.IsTrue(_party.XiaWindUnlocked);
            Assert.IsTrue(_party.IsFormUnlocked(CharacterFormId.XiaWind));
            // Unlock only: not auto-deployed, formation unchanged.
            Assert.IsFalse(_party.IsXiaWindDeployed);
            Assert.AreEqual(-1, _party.FindSlotOfForm(CharacterFormId.XiaWind));
            Assert.AreEqual(CharacterFormId.None, _party.PartySlots[0]);
            Assert.AreEqual(CharacterFormId.LuoClassic, _party.PartySlots[1]);
            Assert.AreEqual(CharacterFormId.None, _party.PartySlots[2]);
        }

        [Test]
        public void BuyWithInsufficientCrystals_FailsAndChangesNothing()
        {
            _party.AddMagicCrystals(99);
            Assert.IsFalse(_party.TryPurchaseXiaWind());
            Assert.AreEqual(99, _party.MagicCrystals);
            Assert.IsFalse(_party.XiaWindUnlocked);
            Assert.IsFalse(_party.IsFormUnlocked(CharacterFormId.XiaWind));
            Assert.IsFalse(_party.IsXiaWindDeployed);
        }

        [Test]
        public void RepeatBuy_FailsWithoutDoubleCharge()
        {
            _party.AddMagicCrystals(250);
            Assert.IsTrue(_party.TryPurchaseXiaWind());
            Assert.AreEqual(150, _party.MagicCrystals);
            Assert.IsFalse(_party.TryPurchaseXiaWind());
            Assert.AreEqual(150, _party.MagicCrystals);
            Assert.IsTrue(_party.XiaWindUnlocked);
        }

        [Test]
        public void ManualDeployAfterBuy_FillsFirstEmptySlot()
        {
            _party.AddMagicCrystals(100);
            Assert.IsTrue(_party.TryPurchaseXiaWind());
            Assert.IsTrue(_party.TryToggleFormInParty(
                CharacterFormId.XiaWind, out string err, out bool deployed));
            Assert.AreEqual("", err);
            Assert.IsTrue(deployed);
            // Default formation [empty, Luo, empty]: first empty is slot 0.
            Assert.AreEqual(CharacterFormId.XiaWind, _party.PartySlots[0]);
            Assert.AreEqual(0, _party.FindSlotOfForm(CharacterFormId.XiaWind));
            Assert.IsTrue(_party.IsXiaWindDeployed);
        }

        [Test]
        public void DeployBeforeUnlock_IsRejected()
        {
            Assert.IsFalse(_party.TryToggleFormInParty(
                CharacterFormId.XiaWind, out string err, out bool deployed));
            Assert.AreEqual("team_locked", err);
            Assert.IsFalse(deployed);
            Assert.IsFalse(_party.IsXiaWindDeployed);
            Assert.AreEqual(CharacterFormId.None, _party.PartySlots[0]);
            Assert.AreEqual(CharacterFormId.LuoClassic, _party.PartySlots[1]);
            Assert.AreEqual(CharacterFormId.None, _party.PartySlots[2]);
        }

        [Test]
        public void FormationAfterBuyAndDeploy_FollowsBusinessRules()
        {
            _party.AddMagicCrystals(100);
            Assert.IsTrue(_party.TryPurchaseXiaWind());
            Assert.IsTrue(_party.TryToggleFormInParty(
                CharacterFormId.XiaWind, out _, out bool deployed));
            Assert.IsTrue(deployed);

            // Classic never occupies a formation slot, before or after.
            Assert.AreEqual(-1, _party.FindSlotOfForm(CharacterFormId.XiaClassic));
            Assert.IsFalse(_party.IsFormUnlocked(CharacterFormId.XiaClassic));
            // Luo stays deployed; each hero at most once in the formation.
            Assert.AreEqual(CharacterFormId.LuoClassic, _party.PartySlots[1]);
            var heroes = new System.Collections.Generic.HashSet<HeroId>();
            foreach (var form in _party.PartySlots)
            {
                if (form == CharacterFormId.None) continue;
                Assert.IsTrue(_party.IsFormUnlocked(form), form.ToString());
                Assert.IsTrue(heroes.Add(CharacterFormMeta.GetBaseHero(form)), form.ToString());
            }
            // Manually deploying wind while opening-classic Xia is fighting
            // hands control to the wind form.
            Assert.AreEqual(CharacterFormId.XiaWind, _party.ActiveFormId);
            // Zhuo is still locked and undeployed; team goal not yet met.
            Assert.IsFalse(_party.IsZhuoDeployed);
            Assert.IsFalse(_party.HasTeamTutorialGoalMet);
        }
    }
}
