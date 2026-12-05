using System;

namespace Temnolessk.Battle
{
    // Чистый C#-класс без Unity: его можно тестировать отдельно.
    public class Fighter
    {
        public string Name;
        public int MaxHp, Hp;
        public int Strength, Agility, Stamina;

        public Fighter(string name, int maxHp, int str = 0, int agi = 0, int sta = 0)
        {
            Name = name; MaxHp = maxHp; Hp = maxHp;
            Strength = str; Agility = agi; Stamina = sta;
        }

        public bool IsAlive { get { return Hp > 0; } }

        public int Get(Stat s)
        {
            switch (s)
            {
                case Stat.Strength: return Strength;
                case Stat.Agility: return Agility;
                case Stat.Stamina: return Stamina;
                default: return 0;
            }
        }

        public void TakeDamage(int dmg) { Hp = Math.Max(0, Hp - Math.Max(0, dmg)); }
        public void Heal(int amount) { Hp = Math.Min(MaxHp, Hp + amount); }
    }
}
