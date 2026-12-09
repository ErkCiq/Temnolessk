using System;

namespace Temnolessk.Gameplay
{
    /// <summary>State for one new game; it is kept in memory, not saved to disk.</summary>
    public sealed class GameState
    {
        public int Gold { get; private set; }
        public int Dexterity { get; private set; }
        public int Day { get; private set; }
        public int LocationsVisited { get; private set; }

        public event Action StateChanged;

        public GameState()
        {
            ResetNewGame();
        }

        public void ResetNewGame()
        {
            Gold = 10;
            Dexterity = 14;
            Day = 1;
            LocationsVisited = 0;
            StateChanged?.Invoke();
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0 || amount > Gold)
                return false;

            Gold -= amount;
            StateChanged?.Invoke();
            return true;
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be positive.");

            if (amount > int.MaxValue - Gold)
                throw new OverflowException("The gold balance cannot exceed Int32.MaxValue.");

            Gold += amount;
            StateChanged?.Invoke();
        }
    }
}
