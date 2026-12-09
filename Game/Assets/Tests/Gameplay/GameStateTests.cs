using System;
using System.Collections.Generic;
using NUnit.Framework;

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
    }
}
