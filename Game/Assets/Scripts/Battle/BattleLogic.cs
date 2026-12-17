using System;
using System.Collections.Generic;

namespace Temnolessk.Battle
{
    public struct RollResult
    {
        public int roll, bonus, dc;
        public bool success, crit, fumble;
        public int Total { get { return roll + bonus; } }
    }

    public class BattleLogic
    {
        public const int HandSize = 3;
        public const int ActionsPerTurn = 2;

        public Fighter Player { get; private set; }
        public Fighter Enemy { get; private set; }
        public EnemyData EnemyInfo { get; private set; }
        public IntentData CurrentIntent { get; private set; }
        public List<CardData> Hand { get; private set; }
        public int ActionPoints { get; private set; }
        public int Turn { get; private set; }

        public event Action<string> OnLog;
        public event Action<RollResult> OnRoll;
        public event Action OnStateChanged;
        public event Action<BattleOutcome> OnBattleEnd;

        readonly List<CardData> deck;
        readonly Queue<EnemyData> remainingEnemies = new Queue<EnemyData>();
        readonly HashSet<CardData> burned = new HashSet<CardData>();

        Zone fullBlock = Zone.None;
        Zone halfBlock = Zone.None;
        int enemyWeaken;
        int enemyEmpower;
        int handPenalty;

        public BattleLogic(Fighter player, EnemyData enemy, List<CardData> deck,
        IEnumerable<EnemyData> nextEnemies = null)
        {
            Player = player;
            EnemyInfo = enemy;
            Enemy = new Fighter(enemy.enemyName, enemy.maxHp);
            this.deck = new List<CardData>(deck);
            Hand = new List<CardData>();
            if (nextEnemies != null)
            {
                foreach (var nextEnemy in nextEnemies)
                {
                    if (nextEnemy != null)
                        remainingEnemies.Enqueue(nextEnemy);
                }
            }
        }

        public BattleOutcome Outcome
        {
            get
            {
                if (!Player.IsAlive) return BattleOutcome.Lose;
                if (!Enemy.IsAlive) return BattleOutcome.Win;
                return BattleOutcome.None;
            }
        }

        public void StartTurn()
        {
            Turn++;
            fullBlock = Zone.None;
            halfBlock = Zone.None;
            enemyWeaken = 0;
            ActionPoints = ActionsPerTurn;

            CurrentIntent = PickIntent();
            Log("Ход " + Turn + ". " + CurrentIntent.text + ".");

            DrawHand(HandSize - handPenalty);
            handPenalty = 0;
            Changed();
        }

        IntentData PickIntent()
        {
            int total = 0;
            foreach (var i in EnemyInfo.intents) total += Math.Max(1, i.weight);
            int r = Dice.Range(0, total);
            foreach (var i in EnemyInfo.intents)
            {
                r -= Math.Max(1, i.weight);
                if (r < 0) return i;
            }
            return EnemyInfo.intents[0];
        }

        void DrawHand(int count)
        {
            Hand.Clear();
            var pool = deck.FindAll(c => !burned.Contains(c));
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Dice.Range(0, i + 1);
                var t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            for (int i = 0; i < count && i < pool.Count; i++) Hand.Add(pool[i]);
            if (CurrentIntent.effect == IntentEffect.Rest
                && Hand.Count > 0
                && !Hand.Exists(card => card.type == CardType.Attack))
            {
                var attack = pool.Find(card => card.type == CardType.Attack);
                if (attack != null)
                    Hand[Hand.Count - 1] = attack;
            }
        }

        public bool CanPlay(CardData card)
        {
            return Outcome == BattleOutcome.None && Hand.Contains(card) && ActionPoints >= card.cost;
        }

        public void PlayCard(CardData card)
        {
            if (!CanPlay(card)) return;
            ActionPoints -= card.cost;
            Hand.Remove(card);

            switch (card.type)
            {
                case CardType.Attack: ResolveAttack(card); break;
                case CardType.Defense: ResolveDefense(card); break;
                case CardType.Item: ResolveItem(card); break;
            }

            if (card.singleUse) burned.Add(card);
            if (!Enemy.IsAlive && remainingEnemies.Count > 0)
            {
                Log(Enemy.Name + " повержен.");
                EnemyInfo = remainingEnemies.Dequeue();
                Enemy = new Fighter(EnemyInfo.enemyName, EnemyInfo.maxHp);
                enemyEmpower = 0;
                Log(Enemy.Name + " вступает в бой.");
                StartTurn();
                return;
            }
            Changed();
            CheckEnd();
        }

        RollResult Roll(int bonus, int dc)
        {
            var r = new RollResult { roll = Dice.D20(), bonus = bonus, dc = dc };
            r.crit = r.roll == 20;
            r.fumble = r.roll == 1;
            r.success = r.crit || (!r.fumble && r.Total >= dc);
            if (OnRoll != null) OnRoll(r);
            return r;
        }

        void ResolveAttack(CardData card)
        {
            var r = Roll(Player.Get(card.stat), EnemyInfo.DcFor(card.zone));
            if (r.fumble)
            {
                burned.Add(card);
                Log(card.title + ": выпала 1 — провал, карта сгорает до конца боя.");
                return;
            }
            if (!r.success)
            {
                Log(card.title + ": " + r.roll + " + " + r.bonus + " = " + r.Total + " < " + r.dc + " — промах.");
                return;
            }
            int dmg = r.crit ? card.value * 2 : card.value;
            Enemy.TakeDamage(dmg);
            enemyWeaken += card.weakenEnemy;
            Log(card.title + ": " + (r.crit ? "КРИТ! " : "") + r.Total + " ≥ " + r.dc + " — " + dmg + " урона.");
        }

        void ResolveDefense(CardData card)
        {
            var r = Roll(Player.Get(card.stat), card.difficulty);
            if (r.fumble)
            {
                burned.Add(card);
                Log(card.title + ": выпала 1 — провал, карта сгорает до конца боя.");
                return;
            }
            if (r.success)
            {
                if (Covers(card.zone, CurrentIntent.zone))
                    fullBlock = card.zone;
                Log(card.title + ": " + r.Total + " ≥ " + r.dc + " — защита (" + ZoneNames.Ru(card.zone) + ") готова.");
                if (r.crit)
                {
                    Enemy.TakeDamage(2);
                    Log("Крит! Контратака: 2 урона.");
                }
            }
            else
            {
                if (fullBlock == Zone.None && Covers(card.zone, CurrentIntent.zone))
                    halfBlock = card.zone;
                Log(card.title + ": " + r.Total + " < " + r.dc + " — защита сработает лишь наполовину.");
            }
        }

        void ResolveItem(CardData card)
        {
            int hpBefore = Player.Hp;
            Player.Heal(card.value);
            int healed = Player.Hp - hpBefore;
            if (healed > 0) Log(card.title + ": +" + healed + " здоровья.");
        }

        public void EndTurn()
        {
            if (Outcome != BattleOutcome.None) return;
            var it = CurrentIntent;

            if (it.effect == IntentEffect.Rest)
            {
                int hpBefore = Enemy.Hp;
                Enemy.Heal(it.effectValue);
                int healed = Enemy.Hp - hpBefore;
                enemyEmpower = it.effectValue;
                if (healed > 0) Log(Enemy.Name + " восстанавливает " + healed + " здоровья. Следующий удар будет сильнее.");
                else if (enemyEmpower > 0) Log(Enemy.Name + " готовится к усиленному удару.");
            }
            else
            {
                int dmg = Math.Max(0, it.damage + enemyEmpower - enemyWeaken);
                enemyEmpower = 0;

                if (Covers(fullBlock, it.zone)) dmg = 0;
                else if (Covers(halfBlock, it.zone)) dmg /= 2;

                Player.TakeDamage(dmg);
                Log(Enemy.Name + " бьёт (" + ZoneNames.Ru(it.zone) + "): " + (dmg == 0 ? "удар отбит!" : dmg + " урона."));

                if (dmg > 0 && it.effect == IntentEffect.KnockDown)
                {
                    handPenalty = 1;
                    Log("Вас сбили с ног: на следующем ходу на одну карту меньше.");
                }

                if (dmg > 0 && it.effect == IntentEffect.Drain)
                {
                    int hpBefore = Enemy.Hp;
                    Enemy.Heal(dmg);
                    int healed = Enemy.Hp - hpBefore;
                    if (healed > 0) Log(Enemy.Name + " пьёт кровь и восстанавливает " + healed + " здоровья.");
                }
            }

            Changed();
            if (!CheckEnd()) StartTurn();
        }


        static bool Covers(Zone block, Zone target)
        {
            if (block == Zone.None || target == Zone.None) return false;
            return block == Zone.Any || block == target;
        }

        bool CheckEnd()
        {
            var o = Outcome;
            if (o == BattleOutcome.None) return false;
            Log(o == BattleOutcome.Win ? Enemy.Name + " повержен." : "Вы теряете сознание…");
            if (OnBattleEnd != null) OnBattleEnd(o);
            return true;
        }

        void Log(string s) { if (OnLog != null) OnLog(s); }
        void Changed() { if (OnStateChanged != null) OnStateChanged(); }
    }
}
