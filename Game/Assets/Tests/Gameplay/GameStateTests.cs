using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Temnolessk.Gameplay.Tests
{
    public sealed class GameStateTests
    {
        [Test]
        public void NewStateHasStoryStartingValues()
        {
            var state = new GameState();

            Assert.That(state.Gold, Is.EqualTo(10));
            Assert.That(state.Dexterity, Is.EqualTo(14));
            Assert.That(state.Day, Is.EqualTo(1));
            Assert.That(state.LocationsVisited, Is.Zero);
        }

        [Test]
        public void NewGameRestoresValuesAfterStateChanges()
        {
            var state = new GameState();
            Assert.That(state.TrySpendGold(3), Is.True);
            Assert.That(state.Gold, Is.EqualTo(7));

            state.ResetNewGame();

            Assert.That(state.Gold, Is.EqualTo(10));
            Assert.That(state.Dexterity, Is.EqualTo(14));
            Assert.That(state.Day, Is.EqualTo(1));
            Assert.That(state.LocationsVisited, Is.Zero);
        }

        [TestCase(-1)]
        [TestCase(int.MinValue)]
        [TestCase(0)]
        [TestCase(11)]
        public void InvalidSpendDoesNotChangeBalance(int amount)
        {
            var state = new GameState();

            Assert.That(state.TrySpendGold(amount), Is.False);
            Assert.That(state.Gold, Is.EqualTo(10));
        }

        [Test]
        public void EconomyFlowChecksFundsAndResetsBalance()
        {
            var state = new GameState();

            Assert.That(state.TrySpendGold(5), Is.True);
            Assert.That(state.Gold, Is.EqualTo(5));
            Assert.That(state.TrySpendGold(8), Is.False);
            Assert.That(state.Gold, Is.EqualTo(5));

            state.AddGold(3);
            Assert.That(state.Gold, Is.EqualTo(8));

            state.ResetNewGame();
            Assert.That(state.Gold, Is.EqualTo(10));
        }

        [TestCase(-1)]
        [TestCase(int.MinValue)]
        [TestCase(0)]
        public void InvalidCreditThrowsWithoutChangingBalance(int amount)
        {
            var state = new GameState();

            Assert.Throws<ArgumentOutOfRangeException>(() => state.AddGold(amount));
            Assert.That(state.Gold, Is.EqualTo(10));
        }

        [Test]
        public void CreditAtIntegerLimitIsSafeAndOverflowDoesNotChangeBalance()
        {
            var state = new GameState();

            state.AddGold(int.MaxValue - state.Gold);
            Assert.That(state.Gold, Is.EqualTo(int.MaxValue));
            int notifications = 0;
            state.StateChanged += () => notifications++;
            Assert.Throws<OverflowException>(() => state.AddGold(1));
            Assert.That(state.Gold, Is.EqualTo(int.MaxValue));
            Assert.That(notifications, Is.Zero);
        }

        [Test]
        public void StateChangedNotifiesAfterSuccessfulEconomyChangesAndReset()
        {
            var state = new GameState();
            var observedBalances = new List<int>();
            state.StateChanged += () => observedBalances.Add(state.Gold);

            Assert.That(state.TrySpendGold(5), Is.True);
            Assert.That(state.TrySpendGold(8), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => state.AddGold(0));
            state.AddGold(3);
            state.ResetNewGame();

            Assert.That(observedBalances, Is.EqualTo(new[] { 5, 8, 10 }));
        }

        [Test]
        public void ResetNotifiesEvenWhenStateAlreadyHasStartingValues()
        {
            var state = new GameState();
            int notifications = 0;
            state.StateChanged += () => notifications++;

            state.ResetNewGame();

            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void FirstDayRecordsUniqueVisitsAndNotifiesAfterCompleteChanges()
        {
            var state = new GameState();
            var snapshots = new List<(int count, bool evening, bool church, bool casino, bool mayor)>();
            state.StateChanged += () => snapshots.Add((state.LocationsVisited, state.IsFirstDayEvening,
                state.VisitedChurch, state.VisitedCasino, state.VisitedMayorHouse));

            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.Church), Is.True);
            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.Church), Is.False);
            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.Casino), Is.True);
            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.MayorHouse), Is.False);

            Assert.That(snapshots, Is.EqualTo(new[]
            {
                (1, false, true, false, false),
                (2, true, true, true, false)
            }));

            state.ResetNewGame();
            Assert.That(state.LocationsVisited, Is.Zero);
            Assert.That(state.IsFirstDayEvening, Is.False);
            Assert.That(state.VisitedChurch || state.VisitedCasino || state.VisitedMayorHouse, Is.False);
            Assert.That(snapshots.Count, Is.EqualTo(3));
            Assert.That(snapshots[2], Is.EqualTo((0, false, false, false, false)));
        }

        [Test]
        public void InvalidFirstDayLocationDoesNotChangeStateOrNotify()
        {
            var state = new GameState();
            int notifications = 0;
            state.StateChanged += () => notifications++;

            Assert.That(state.TryRecordFirstVisit((FirstDayLocation)999), Is.False);
            Assert.That(state.LocationsVisited, Is.Zero);
            Assert.That(state.IsFirstDayEvening, Is.False);
            Assert.That(notifications, Is.Zero);
        }

        [Test]
        public void VisitingLocationsDoesNotAutomaticallyAwardClues()
        {
            var state = new GameState();

            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.Church), Is.True);
            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.Casino), Is.True);
            Assert.That(state.CryptFound, Is.False);
            Assert.That(state.CasinoClue, Is.False);
            Assert.That(state.MayorClue, Is.False);
            Assert.That(state.LetterFound, Is.False);
        }

        [Test]
        public void StoryFactsNotifyOnlyOnChangeAndResetTogether()
        {
            var state = new GameState();
            int notifications = 0;
            state.StateChanged += () => notifications++;

            Assert.That(state.RecordRumConsumed(), Is.True);
            Assert.That(state.RecordCasinoClue(), Is.True);
            Assert.That(state.RecordCryptFound(), Is.True);
            Assert.That(state.RecordDeaconLetterRead(), Is.True);
            Assert.That(state.RecordIsoldaMet(), Is.True);
            Assert.That(state.RecordInvitationAccepted(), Is.True);
            Assert.That(state.RecordRumConsumed(), Is.False);
            Assert.That(state.RecordCasinoClue(), Is.False);
            Assert.That(state.RecordCryptFound(), Is.False);
            Assert.That(state.RecordDeaconLetterRead(), Is.False);
            Assert.That(state.RecordIsoldaMet(), Is.False);
            Assert.That(state.RecordInvitationAccepted(), Is.False);
            Assert.That(state.IsIntoxicated && state.CasinoClue && state.CryptFound &&
                state.MayorClue && state.LetterFound && state.IsoldaMet && state.IsoldaInvitation, Is.True);
            Assert.That(notifications, Is.EqualTo(6));

            state.ResetNewGame();

            Assert.That(state.IsIntoxicated || state.CasinoClue || state.CryptFound ||
                state.MayorClue || state.LetterFound || state.IsoldaMet || state.IsoldaInvitation, Is.False);
            Assert.That(notifications, Is.EqualTo(7));
        }

        [Test]
        public void ReadingDeaconLetterSetsBothFlagsBeforeOneNotification()
        {
            var state = new GameState();
            var observed = new List<(bool clue, bool letter)>();
            state.StateChanged += () => observed.Add((state.MayorClue, state.LetterFound));

            Assert.That(state.RecordDeaconLetterRead(), Is.True);
            Assert.That(state.RecordDeaconLetterRead(), Is.False);
            Assert.That(observed, Is.EqualTo(new[] { (true, true) }));
        }

        [Test]
        public void NewGameNotifiesAfterGoldVisitsAndStoryFactsAreAllReset()
        {
            var state = new GameState();
            Assert.That(state.TrySpendGold(5), Is.True);
            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.Casino), Is.True);
            Assert.That(state.RecordCasinoClue(), Is.True);
            Assert.That(state.RecordDeaconLetterRead(), Is.True);
            var snapshots = new List<(int gold, int visits, bool visited, bool casinoClue, bool letter, bool mayorClue)>();
            state.StateChanged += () => snapshots.Add((state.Gold, state.LocationsVisited, state.VisitedCasino,
                state.CasinoClue, state.LetterFound, state.MayorClue));

            state.ResetNewGame();

            Assert.That(snapshots, Is.EqualTo(new[] { (10, 0, false, false, false, false) }));
        }

        [Test]
        public void JsonSnapshotRoundTripsCompleteStateAndNotifiesOnce()
        {
            var source = new GameState();
            Assert.That(source.TrySpendGold(2), Is.True);
            Assert.That(source.TryRecordFirstVisit(FirstDayLocation.Church), Is.True);
            Assert.That(source.TryRecordFirstVisit(FirstDayLocation.Casino), Is.True);
            source.RecordRumConsumed();
            source.RecordCasinoClue();
            source.RecordCryptFound();
            source.RecordDeaconLetterRead();
            source.RecordIsoldaMet();
            source.RecordInvitationAccepted();
            source.RecordBoxQuestAccepted();
            Assert.That(source.TryBookFirstNightLodging(FirstNightLodging.Stable), Is.True);
            source.RecordFirstNightLocation();
            source.RecordNightFightStarted();
            source.TryRecordHuntersCombatResult(true);

            GameStateSnapshot snapshot = source.ExportState();
            string json = JsonUtility.ToJson(snapshot);
            GameStateSnapshot decoded = JsonUtility.FromJson<GameStateSnapshot>(json);
            var restored = new GameState();
            int notifications = 0;
            restored.StateChanged += () =>
            {
                notifications++;
                Assert.That(JsonUtility.ToJson(restored.ExportState()), Is.EqualTo(json));
            };
            Assert.That(restored.TryRestoreState(decoded), Is.True);
            Assert.That(notifications, Is.EqualTo(1));
            snapshot.Gold = 999;
            decoded.Gold = 123;
            Assert.That(source.Gold, Is.EqualTo(5));
            Assert.That(restored.Gold, Is.EqualTo(5));
        }

        [Test]
        public void InvalidSnapshotNeverChangesStateOrNotifies()
        {
            var state = new GameState();
            state.TrySpendGold(2);
            string original = JsonUtility.ToJson(state.ExportState());
            int notifications = 0;
            state.StateChanged += () => notifications++;
            var invalid = new List<GameStateSnapshot>();
            invalid.Add(null);
            GameStateSnapshot badVersion = state.ExportState(); badVersion.Version = 2; invalid.Add(badVersion);
            GameStateSnapshot negativeGold = state.ExportState(); negativeGold.Gold = -1; invalid.Add(negativeGold);
            GameStateSnapshot wrongVisits = state.ExportState(); wrongVisits.VisitedChurch = true; invalid.Add(wrongVisits);
            GameStateSnapshot badLodging = state.ExportState(); badLodging.Lodging = (FirstNightLodging)999; invalid.Add(badLodging);
            GameStateSnapshot badNight = state.ExportState(); badNight.NightLocation = FirstNightLocation.Room; invalid.Add(badNight);
            GameStateSnapshot badFight = state.ExportState(); badFight.NightFightStarted = true; invalid.Add(badFight);
            GameStateSnapshot badHunters = state.ExportState(); badHunters.HuntersDefeated = true; invalid.Add(badHunters);

            foreach (GameStateSnapshot snapshot in invalid)
            {
                Assert.That(state.TryRestoreState(snapshot), Is.False);
                Assert.That(JsonUtility.ToJson(state.ExportState()), Is.EqualTo(original));
            }
            Assert.That(notifications, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HuntersOutcomeSetsFactsOnceAndResetClearsThem(bool victory)
        {
            var state = new GameState();
            int notifications = 0;
            state.StateChanged += () => notifications++;
            Assert.That(state.TryRecordHuntersCombatResult(victory), Is.True);
            Assert.That(state.HuntersCombatResolved, Is.True);
            Assert.That(state.HuntersDefeated, Is.EqualTo(victory));
            Assert.That(state.AlchemistHelped, Is.EqualTo(victory));
            Assert.That(state.AlchemistExiled, Is.True);
            Assert.That(state.TryRecordHuntersCombatResult(!victory), Is.False);
            Assert.That(notifications, Is.EqualTo(1));
            state.ResetNewGame();
            Assert.That(state.HuntersCombatResolved || state.HuntersDefeated || state.AlchemistHelped || state.AlchemistExiled, Is.False);
            Assert.That(notifications, Is.EqualTo(2));
        }
    }
}
