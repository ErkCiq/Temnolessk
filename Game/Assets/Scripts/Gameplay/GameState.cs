namespace Temnolessk.Gameplay
{
    /// <summary>State for one new game; it is kept in memory, not saved to disk.</summary>
    public sealed class GameState
    {
        public int Gold { get; private set; }
        public int Dexterity { get; private set; }
        public int Day { get; private set; }
        public int LocationsVisited { get; private set; }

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
        }

        // A minimal mutation for the first stage; purchases are added separately.
        public bool TrySpendGold(int amount)
        {
            if (amount <= 0 || amount > Gold)
                return false;

            Gold -= amount;
            return true;
        }
    }
}
