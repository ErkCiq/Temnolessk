using UnityEngine;

namespace Temnolessk.Battle
{
    [CreateAssetMenu(fileName = "Card", menuName = "Temnolessk/Card")]
    public class CardData : ScriptableObject
    {
        public string title = "Рубящий в корпус";
        [TextArea] public string description;
        public CardType type = CardType.Attack;
        public Zone zone = Zone.Body;
        public Stat stat = Stat.Strength;
        public int difficulty = 10;
        public int value = 4;
        public int cost = 1;
        public int weakenEnemy = 0;
        public bool singleUse = false;
    }
}
