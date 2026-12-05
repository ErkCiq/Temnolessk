using UnityEngine;

namespace Temnolessk.Battle
{
    // Карта-приём. Создаётся в редакторе: ПКМ в Project → Create → Temnolessk → Card.
    [CreateAssetMenu(fileName = "Card", menuName = "Temnolessk/Card")]
    public class CardData : ScriptableObject
    {
        public string title = "Рубящий в корпус";
        [TextArea] public string description;
        public CardType type = CardType.Attack;
        public Zone zone = Zone.Body;        // куда бьём (атака) или что закрываем (защита)
        public Stat stat = Stat.Strength;    // какой модификатор прибавляем к d20
        public int difficulty = 10;          // КС для защиты; для атаки КС берётся из врага по зоне
        public int value = 4;                // урон / лечение
        public int cost = 1;                 // очки действия
        public int weakenEnemy = 0;          // на сколько ослабить следующий удар врага (Подсечка)
        public bool singleUse = false;       // предметы сгорают после использования
    }
}
