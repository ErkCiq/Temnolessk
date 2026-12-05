using System.Collections.Generic;
using UnityEngine;

namespace Temnolessk.Battle
{
    // Стартовые данные «из коробки», чтобы бой запустился сразу.
    // Позже заменяются ассетами CardData / EnemyData, созданными в редакторе.
    public static class DemoData
    {
        static CardData Card(string title, CardType type, Zone zone, Stat stat, int dc, int value,
                             int weaken = 0, bool singleUse = false)
        {
            var c = ScriptableObject.CreateInstance<CardData>();
            c.title = title; c.type = type; c.zone = zone; c.stat = stat;
            c.difficulty = dc; c.value = value; c.weakenEnemy = weaken; c.singleUse = singleUse;
            c.name = title;
            return c;
        }

        public static List<CardData> StarterDeck()
        {
            return new List<CardData>
            {
                Card("Удар в голову",    CardType.Attack,  Zone.Head, Stat.Strength, 0, 6),
                Card("Рубящий в корпус", CardType.Attack,  Zone.Body, Stat.Strength, 0, 4),
                Card("Подсечка",         CardType.Attack,  Zone.Legs, Stat.Strength, 0, 3, weaken: 2),
                Card("Поднять щит",      CardType.Defense, Zone.Head, Stat.Stamina,  8, 0),
                Card("Закрыть корпус",   CardType.Defense, Zone.Body, Stat.Stamina,  8, 0),
                Card("Отскок",           CardType.Defense, Zone.Legs, Stat.Agility,  8, 0),
                Card("Уклонение",        CardType.Defense, Zone.Any,  Stat.Agility, 13, 0),
                Card("Глоток эля",       CardType.Item,    Zone.None, Stat.None,     0, 4, singleUse: true),
            };
        }

        // Ночь 1: вампир-убийца низшего ранга
        public static EnemyData VampireAssassin()
        {
            var e = ScriptableObject.CreateInstance<EnemyData>();
            e.enemyName = "Вампир-убийца";
            e.maxHp = 14; e.dcHead = 14; e.dcBody = 10; e.dcLegs = 12;
            e.intents = new List<IntentData>
            {
                new IntentData { text = "Вампир заносит когти над вашей головой", zone = Zone.Head, damage = 5 },
                new IntentData { text = "Вампир целится когтями в живот", zone = Zone.Body, damage = 4 },
                new IntentData { text = "Вампир метит вам по ногам", zone = Zone.Legs, damage = 3, effect = IntentEffect.KnockDown },
                new IntentData { text = "Вампир тянется к вашей шее", zone = Zone.Head, damage = 3, effect = IntentEffect.Drain },
                new IntentData { text = "Вампир отступает в тень и выжидает", zone = Zone.None, damage = 0, effect = IntentEffect.Rest, effectValue = 2 },
            };
            return e;
        }
    }
}
