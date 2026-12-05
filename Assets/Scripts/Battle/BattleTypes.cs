// Общие типы боевой системы.
namespace Temnolessk.Battle
{
    public enum Zone { None, Head, Body, Legs, Any }      // зоны удара/блока (Any — для уклонения)
    public enum CardType { Attack, Defense, Item }
    public enum Stat { None, Strength, Agility, Stamina }
    public enum IntentEffect { None, KnockDown, Rest, Drain } // сбить с ног / передышка / вампирский укус
    public enum BattleOutcome { None, Win, Lose }

    public static class ZoneNames
    {
        public static string Ru(Zone z)
        {
            switch (z)
            {
                case Zone.Head: return "голова";
                case Zone.Body: return "корпус";
                case Zone.Legs: return "ноги";
                case Zone.Any: return "любая";
                default: return "—";
            }
        }
    }
}
