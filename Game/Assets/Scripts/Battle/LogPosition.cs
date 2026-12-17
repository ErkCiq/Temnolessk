using System;

namespace Temnolessk.Battle
{
    internal static class LogPosition
    {
        public static float AfterAppend(float oldRange, float offset, float newRange, float trimmed)
        {
            // Top-pivot content scrolls upwards in positive canvas units.
            if (oldRange - offset <= 2f) return newRange;
            return Math.Min(newRange, Math.Max(0f, offset - trimmed));
        }
    }
}
