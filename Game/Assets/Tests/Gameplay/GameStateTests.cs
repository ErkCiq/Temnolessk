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
        [TestCase(0)]
        [TestCase(11)]
        public void InvalidSpendDoesNotChangeBalance(int amount)
        {
            var state = new GameState();

            Assert.That(state.TrySpendGold(amount), Is.False);
            Assert.That(state.Gold, Is.EqualTo(10));
        }
    }
}
