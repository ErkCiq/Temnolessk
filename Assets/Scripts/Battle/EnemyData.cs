using System.Collections.Generic;
using UnityEngine;

namespace Temnolessk.Battle
{
    [System.Serializable]
    public class IntentData
    {
        public string text = "Вампир заносит когти над головой";
        public Zone zone = Zone.Head;     // None — действие без удара (передышка)
        public int damage = 5;
        public IntentEffect effect = IntentEffect.None;
        public int effectValue = 0;        // сколько лечит / на сколько усиливает
        public int weight = 1;             // вес при случайном выборе
    }

    // Враг. Create → Temnolessk → Enemy.
    [CreateAssetMenu(fileName = "Enemy", menuName = "Temnolessk/Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string enemyName = "Вампир-убийца";
        public int maxHp = 14;
        [Header("Сложность попадания по зонам (КС)")]
        public int dcHead = 14;
        public int dcBody = 10;
        public int dcLegs = 12;
        public List<IntentData> intents = new List<IntentData>();

        public int DcFor(Zone z)
        {
            switch (z)
            {
                case Zone.Head: return dcHead;
                case Zone.Legs: return dcLegs;
                default: return dcBody;
            }
        }
    }
}
