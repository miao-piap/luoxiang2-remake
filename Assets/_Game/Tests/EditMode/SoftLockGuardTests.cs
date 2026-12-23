using System;
using System.Reflection;
using Luo2.Core;
using Luo2.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Luo2.Tests.EditMode
{
    // v49 anti-softlock batch: pause owner stack, pointer press
    // tracking, encounter-completion watchdog, zone-transition
    // completion guarantee.
    internal static class Reflect
    {
        public static void Set(object obj, string name, object value)
        {
            var type = obj.GetType();
            var field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
                        ?? type.GetField($"<{name}>k__BackingField",
                            BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"field {name} not found on {type.Name}");
            field.SetValue(obj, value);
        }

        public static object Get(object obj, string name)
        {
            var type = obj.GetType();
            var field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
                        ?? type.GetField($"<{name}>k__BackingField",
                            BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"field {name} not found on {type.Name}");
            return field.GetValue(obj);
        }

        public static void Call(object obj, string name, params object[] args)
        {
            var method = obj.GetType().GetMethod(name,
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method, $"method {name} not found on {obj.GetType().Name}");
            method.Invoke(obj, args);
        }
    }

    public sealed class PointerPressTrackerTests
    {
        [Test]
        public void PressRelease_FiresTransitionOnce()
        {
            var t = new PointerPressTracker();
            Assert.IsTrue(t.Press(1));
            Assert.IsTrue(t.IsPressed);
            Assert.IsTrue(t.Release(1));
            Assert.IsFalse(t.IsPressed);
        }

        [Test]
        public void SecondFingerUp_DoesNotReleaseWhileFirstHolds()
        {
            var t = new PointerPressTracker();
            Assert.IsTrue(t.Press(1));
            Assert.IsFalse(t.Press(2));   // already pressed, no new transition
            Assert.IsFalse(t.Release(2)); // first finger still holds
            Assert.IsTrue(t.IsPressed);
            Assert.IsTrue(t.Release(1));
            Assert.IsFalse(t.IsPressed);
        }

        [Test]
        public void SlideOutThenUp_DoesNotDoubleRelease()
        {
            var t = new PointerPressTracker();
            t.Press(7);
            Assert.IsTrue(t.Release(7));  // pointer exit
            Assert.IsFalse(t.Release(7)); // late pointer up: no-op
            Assert.IsFalse(t.IsPressed);
        }

        [Test]
        public void ReleaseAll_ClearsEveryPointer()
        {
            var t = new PointerPressTracker();
            t.Press(1);
            t.Press(2);
            Assert.IsTrue(t.ReleaseAll());
            Assert.IsFalse(t.IsPressed);
            Assert.AreEqual(0, t.PointerCount);
            Assert.IsFalse(t.ReleaseAll()); // already released
        }
    }

    public sealed class PauseStackTests
    {
        private GameObject _go;
        private GameFeelDirector _feel;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("FeelUnderTest");
            _feel = _go.AddComponent<GameFeelDirector>();
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            _feel.ClearAllPauses();
            UnityEngine.Object.DestroyImmediate(_go);
            Time.timeScale = 1f;
        }

        [Test]
        public void ClosingMenuOverTutorial_KeepsTimeFrozen()
        {
            _feel.AcquirePause(PauseOwner.TutorialDialogue);
            _feel.AcquirePause(PauseOwner.PauseMenu);
            Assert.IsTrue(_feel.IsTimeFrozen);
            Assert.AreEqual(0f, Time.timeScale);

            _feel.ReleasePause(PauseOwner.PauseMenu);
            Assert.IsTrue(_feel.IsTimeFrozen, "tutorial layer must keep time frozen");
            Assert.IsFalse(_feel.IsPaused);
            Assert.IsTrue(_feel.IsTutorialModalPaused);
            Assert.AreEqual(0f, Time.timeScale);

            _feel.ReleasePause(PauseOwner.TutorialDialogue);
            Assert.IsFalse(_feel.IsTimeFrozen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void DuplicateAcquireAndRelease_AreIdempotent()
        {
            _feel.AcquirePause(PauseOwner.Shop);
            _feel.AcquirePause(PauseOwner.Shop);
            Assert.AreEqual(1, _feel.PauseLayerCount);
            _feel.ReleasePause(PauseOwner.Shop);
            Assert.IsFalse(_feel.IsTimeFrozen);
            _feel.ReleasePause(PauseOwner.Shop); // no-op, must not throw or unfreeze others
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void ReleaseMenuPauses_LeavesTutorialLayer()
        {
            _feel.AcquirePause(PauseOwner.TutorialDialogue);
            _feel.AcquirePause(PauseOwner.Shop);
            _feel.AcquirePause(PauseOwner.Team);
            _feel.ReleaseMenuPauses();
            Assert.IsFalse(_feel.IsPaused);
            Assert.IsTrue(_feel.IsTimeFrozen);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [Test]
        public void ClearAllPauses_RestoresTime()
        {
            _feel.AcquirePause(PauseOwner.Cutscene);
            _feel.AcquirePause(PauseOwner.PauseMenu);
            _feel.ClearAllPauses();
            Assert.AreEqual(0, _feel.PauseLayerCount);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void StoryBacklogPause_FreezesAndUnfreezesCleanly_AndStacksWithPauseMenu()
        {
            _feel.AcquirePause(PauseOwner.StoryBacklog);
            Assert.IsTrue(_feel.IsPaused);
            Assert.IsTrue(_feel.IsTimeFrozen);
            Assert.AreEqual(0f, Time.timeScale);

            _feel.ReleasePause(PauseOwner.StoryBacklog);
            Assert.IsFalse(_feel.IsPaused);
            Assert.IsFalse(_feel.IsTimeFrozen);
            Assert.AreEqual(1f, Time.timeScale);

            _feel.AcquirePause(PauseOwner.PauseMenu);
            _feel.AcquirePause(PauseOwner.StoryBacklog);
            _feel.ReleasePause(PauseOwner.StoryBacklog);
            Assert.IsTrue(_feel.IsPaused, "PauseMenu layer must remain active after closing StoryBacklog");
            Assert.IsTrue(_feel.IsTimeFrozen);
            Assert.AreEqual(0f, Time.timeScale);

            _feel.AcquirePause(PauseOwner.StoryBacklog);
            _feel.ReleaseMenuPauses();
            Assert.IsFalse(_feel.IsPaused, "ReleaseMenuPauses must also clear StoryBacklog");
            Assert.AreEqual(1f, Time.timeScale);
        }
    }

    public sealed class LuoChargeCancelTests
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
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_go);

        [Test]
        public void CancelActiveAttack_ClearsLuoChargeState()
        {
            Reflect.Set(_party, "_luoCharging", true);
            Reflect.Set(_party, "_luoChargeTimer", 0.75f);
            Reflect.Set(_party, "_luoChargeFullNotified", true);

            Reflect.Call(_party, "CancelActiveAttack");

            Assert.IsFalse((bool)Reflect.Get(_party, "_luoCharging"));
            Assert.AreEqual(0f, (float)Reflect.Get(_party, "_luoChargeTimer"));
            Assert.IsFalse((bool)Reflect.Get(_party, "_luoChargeFullNotified"));
        }
    }

    public sealed class EncounterWatchdogTests
    {
        private GameObject _go;
        private Chapter1StageDirector _stage;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("StageUnderTest");
            _stage = _go.AddComponent<Chapter1StageDirector>();
            Reflect.Set(_stage, "IsPlaying", true);
            Reflect.Set(_stage, "_encounterGraceUntilRealtime", 0.0);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_go);

        [Test]
        public void WaveWithNoLiveEnemies_CompletesByWatchdog_Once()
        {
            Reflect.Set(_stage, "_arenaLocked", true);
            Reflect.Set(_stage, "ActiveWaveIndex", 0);

            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.IsFalse(_stage.IsArenaLocked);
            Assert.AreEqual(1, _stage.ClearedWaveCount);
            Assert.AreEqual(-1, _stage.ActiveWaveIndex);

            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.AreEqual(1, _stage.ClearedWaveCount, "must not double-count");
        }

        [Test]
        public void PendingSpawnRetry_BlocksCompletionUntilCancelled()
        {
            Reflect.Set(_stage, "_arenaLocked", true);
            Reflect.Set(_stage, "ActiveWaveIndex", 0);
            // enemyPrefabs is null: the spawn fails and queues a retry.
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("No enemy prefab for Guard"));
            Reflect.Call(_stage, "SpawnWithRetry", EnemyId.Guard, 10f, -3.9f, null, null);

            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.IsTrue(_stage.IsArenaLocked, "retry outstanding: arena stays locked");
            Assert.AreEqual(0, _stage.ClearedWaveCount);

            Reflect.Call(_stage, "ClearSpawnedEnemies"); // cancels pending retries
            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.IsFalse(_stage.IsArenaLocked);
            Assert.AreEqual(1, _stage.ClearedWaveCount);
        }

        [Test]
        public void BossSpawnFailed_ChapterCompletesByFallback()
        {
            Reflect.Set(_stage, "_arenaLocked", true);
            Reflect.Set(_stage, "_bossSpawnedThisStage", true);
            // ActiveBoss stays null: the boss never spawned.

            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.IsTrue(_stage.IsChapterCleared);
            Assert.IsFalse(_stage.IsPlaying);
            Assert.IsFalse(_stage.IsArenaLocked);
        }

        [Test]
        public void AmbushWithNoLiveEnemies_CompletesByWatchdog()
        {
            Reflect.Set(_stage, "_arenaLocked", true);
            Reflect.Set(_stage, "PostGateAmbushActive", true);

            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.IsFalse(_stage.PostGateAmbushActive);
            Assert.IsTrue(_stage.PostGateAmbushCleared);
            Assert.IsFalse(_stage.IsArenaLocked);
        }

        [Test]
        public void GateGuardMissing_TutorialAdvancesToShieldGuard()
        {
            Reflect.Set(_stage, "IsGateTutorialActive", true);
            Reflect.Set(_stage, "TutorialPhase", GateTutorialPhase.FightGrandpa);
            // GateTutorialGuard null and no spawn pending: guard is gone.
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Gate tutorial guard missing"));
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("No enemy prefab for Guard"));
            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.AreEqual(GateTutorialPhase.FightShieldGuardWait60Hp, _stage.TutorialPhase);
            Assert.IsTrue((bool)Reflect.Get(_stage, "_shieldGuardSpawnPending"),
                "shield guard spawn (retry) must be in flight");
        }

        [Test]
        public void ShieldGuardMissing_GateOpensByFallback()
        {
            Reflect.Set(_stage, "IsGateTutorialActive", true);
            Reflect.Set(_stage, "TutorialPhase", GateTutorialPhase.TeachPotion);

            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Tutorial shield guard missing"));
            Reflect.Call(_stage, "WatchdogStuckEncounters");
            Assert.AreEqual(GateTutorialPhase.Completed, _stage.TutorialPhase);
            Assert.IsFalse(_stage.IsGateTutorialActive);
        }
    }

    public sealed class ZoneTransitionTests
    {
        private GameObject _go;
        private Chapter1StageDirector _stage;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("StageUnderTest");
            _stage = _go.AddComponent<Chapter1StageDirector>();
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_go);

        [Test]
        public void Transition_RunsExactlyOnce_AndStaleGenerationIgnored()
        {
            int runs = 0;
            Reflect.Call(_stage, "BeginZoneTransition", new Action(() => runs++));
            int generation = (int)Reflect.Get(_stage, "_zoneTransitionGeneration");

            Reflect.Call(_stage, "CompleteZoneTransition", generation + 99);
            Assert.AreEqual(0, runs, "stale generation must not run the switch");

            Reflect.Call(_stage, "CompleteZoneTransition", generation);
            Assert.AreEqual(1, runs);

            Reflect.Call(_stage, "CompleteZoneTransition", generation);
            Assert.AreEqual(1, runs, "switch must run exactly once");
        }

        [Test]
        public void CancelledTransition_NeverRuns()
        {
            int runs = 0;
            Reflect.Call(_stage, "BeginZoneTransition", new Action(() => runs++));
            int generation = (int)Reflect.Get(_stage, "_zoneTransitionGeneration");
            Reflect.Call(_stage, "CancelZoneTransition");
            Reflect.Call(_stage, "CompleteZoneTransition", generation);
            Assert.AreEqual(0, runs);
        }
    }
}
