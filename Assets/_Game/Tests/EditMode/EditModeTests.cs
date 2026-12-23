using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Luo2.Core;
using Luo2.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Luo2.Tests.EditMode
{
    // v18 EditMode tests. Pure-logic coverage only; no business code changed.
    public sealed class SaveDataTests
    {
        [Test]
        public void Defaults_AreSimplifiedChineseAndVersion4()
        {
            var d = new SaveData();
            Assert.AreEqual(4, d.version);
            Assert.AreEqual("zh", d.language);
            Assert.IsTrue(d.fullscreen);
            Assert.AreEqual(3, d.slots.Length);
        }

        [Test]
        public void SlotDefaults_OpeningFormationHasLuoOnly()
        {
            var s = new SaveSlotEntry();
            Assert.AreEqual((int)CharacterFormId.None, s.partySlot0);
            Assert.AreEqual((int)CharacterFormId.LuoClassic, s.partySlot1);
            Assert.AreEqual(-1, s.activeSlotIndex);
            Assert.IsFalse(s.xiaWindUnlocked);
        }

        [Test]
        public void JsonRoundtrip_PreservesFields()
        {
            var d = new SaveData { language = "en", checkpointIndex = 2, bgmVolume = 0.5f };
            d.slots[0] = new SaveSlotEntry { occupied = true, magicCrystals = 137, xiaWindUnlocked = true };
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            Assert.AreEqual("en", back.language);
            Assert.AreEqual(2, back.checkpointIndex);
            Assert.AreEqual(0.5f, back.bgmVolume, 0.0001f);
            Assert.AreEqual(137, back.slots[0].magicCrystals);
            Assert.IsTrue(back.slots[0].xiaWindUnlocked);
        }

        [Test]
        public void EnumValues_AreStableForSaveCompatibility()
        {
            Assert.AreEqual(0, (int)CharacterFormId.None);
            Assert.AreEqual(1, (int)CharacterFormId.LuoClassic);
            Assert.AreEqual(2, (int)CharacterFormId.XiaClassic);
            Assert.AreEqual(3, (int)CharacterFormId.XiaWind);
            Assert.AreEqual(4, (int)CharacterFormId.ZhuoNinja);
        }
    }

    public sealed class FormationRuleTests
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
        public void Classic_IsNeverSelectable()
        {
            Assert.IsFalse(_party.IsFormUnlocked(CharacterFormId.XiaClassic));
            Assert.IsFalse(_party.TryToggleFormInParty(CharacterFormId.XiaClassic, out string err, out bool deployed));
            Assert.AreEqual("team_locked", err);
            Assert.IsFalse(deployed);
        }

        [Test]
        public void Luo_IsSelectable_WindAndZhuoLockedBeforeUnlock()
        {
            Assert.IsTrue(_party.IsFormUnlocked(CharacterFormId.LuoClassic));
            Assert.IsFalse(_party.IsFormUnlocked(CharacterFormId.XiaWind));
            Assert.IsFalse(_party.IsFormUnlocked(CharacterFormId.ZhuoNinja));
            Assert.IsFalse(_party.IsFormUnlocked(CharacterFormId.None));
        }

        [Test]
        public void DefaultFormation_LuoDeployedOthersEmpty()
        {
            Assert.AreEqual(CharacterFormId.None, _party.PartySlots[0]);
            Assert.AreEqual(CharacterFormId.LuoClassic, _party.PartySlots[1]);
            Assert.AreEqual(CharacterFormId.None, _party.PartySlots[2]);
            Assert.AreEqual(CharacterFormId.XiaClassic, _party.ActiveFormId);
        }

        [Test]
        public void RemovingLastDeployedHero_IsRejected()
        {
            Assert.IsFalse(_party.TryToggleFormInParty(CharacterFormId.LuoClassic, out string err, out _));
            Assert.AreEqual("team_err_last_hero", err);
            Assert.AreEqual(CharacterFormId.LuoClassic, _party.PartySlots[1]);
        }
    }

    public sealed class HitFeedbackProfileTests
    {
        private static readonly CharacterFormId[] Forms =
        {
            CharacterFormId.LuoClassic, CharacterFormId.XiaClassic,
            CharacterFormId.XiaWind, CharacterFormId.ZhuoNinja
        };

        [Test]
        public void PitchOffset_StayInSaneRange()
        {
            foreach (var form in Forms)
            foreach (bool finisher in new[] { false, true })
            {
                float pitch = GameFeelDirector.NormalHitPitchOffset(form, finisher);
                Assert.GreaterOrEqual(pitch, -0.15f, form.ToString());
                Assert.LessOrEqual(pitch, 0.15f, form.ToString());
            }
        }

        [Test]
        public void Finisher_PitchFartherFromZeroThanNormal()
        {
            foreach (var form in Forms)
                Assert.GreaterOrEqual(
                    System.Math.Abs(GameFeelDirector.NormalHitPitchOffset(form, true)),
                    System.Math.Abs(GameFeelDirector.NormalHitPitchOffset(form, false)), form.ToString());
        }

        [Test]
        public void PitchOffset_LuoHeavyLow_ZhuoLightHigh()
        {
            Assert.Less(GameFeelDirector.NormalHitPitchOffset(CharacterFormId.LuoClassic, false), 0f);
            Assert.Greater(GameFeelDirector.NormalHitPitchOffset(CharacterFormId.ZhuoNinja, false), 0f);
            Assert.Less(
                GameFeelDirector.NormalHitPitchOffset(CharacterFormId.LuoClassic, false),
                GameFeelDirector.NormalHitPitchOffset(CharacterFormId.ZhuoNinja, false));
        }
    }

    public sealed class HotUpdateTrustTests
    {
        [Test]
        public void CanonicalText_FieldOrderAndShaLowercase()
        {
            var m = new HotUpdateManifest
            {
                clientVersion = "0.03", contentVersion = 4,
                contentZipUrl = "https://github.com/miao-piap/luoxiang2-remake/releases/download/x/p.zip",
                contentSha256 = new string('A', 64),
                announcementId = "v0.03", announcementTitle = "t",
                announcementDate = "2026-12-23", announcementBody = "b"
            };
            string[] lines = HotUpdateService.CanonicalManifestText(m).Split('\n');
            Assert.AreEqual(11, lines.Length);
            Assert.AreEqual("0.03", lines[0]);
            Assert.AreEqual("4", lines[1]);
            Assert.AreEqual(new string('a', 64), lines[3]);
        }

        [Test]
        public void UnsignedManifest_IsRejected()
        {
            var method = typeof(HotUpdateService).GetMethod("IsManifestTrusted",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var m = new HotUpdateManifest { signature = "" };
            Assert.IsFalse((bool)method.Invoke(null, new object[] { m }));
            m.signature = "AAAA";
            Assert.IsFalse((bool)method.Invoke(null, new object[] { m }));
        }
    }

    public sealed class LocTableTests
    {
        [Test]
        public void Table_HasKeysAndNoNullPairs()
        {
            var field = typeof(Loc).GetField("Table", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, "Loc.Table not found");
            var table = (IDictionary)field.GetValue(null);
            Assert.Greater(table.Count, 100);
            foreach (DictionaryEntry entry in table)
            {
                var pair = entry.Value;
                var type = pair.GetType();
                string en = (string)type.GetField("Item1").GetValue(pair);
                string zh = (string)type.GetField("Item2").GetValue(pair);
                Assert.IsNotNull(en, (string)entry.Key);
                Assert.IsNotNull(zh, (string)entry.Key);
            }
        }

        [Test]
        public void KnownKeys_ResolveToText()
        {
            Assert.AreNotEqual("game_title", Loc.Get("game_title"));
            Assert.AreNotEqual("btn_start", Loc.Get("btn_start"));
            Assert.AreEqual("no_such_key_xyz", Loc.Get("no_such_key_xyz"));
        }
    }
}
