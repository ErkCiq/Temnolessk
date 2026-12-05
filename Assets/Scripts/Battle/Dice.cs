using System;

namespace Temnolessk.Battle
{
    // Все броски в одном месте: легко зафиксировать seed для тестов.
    public static class Dice
    {
        static Random rng = new Random();

        public static void Seed(int seed) { rng = new Random(seed); }
        public static int D20() { return rng.Next(1, 21); }
        public static int Range(int minInclusive, int maxExclusive) { return rng.Next(minInclusive, maxExclusive); }
    }
}
