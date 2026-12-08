using System;

namespace BlindProtocol.Multiplayer
{
    public static class PoseCorrectionProtocol
    {
        public static uint Next(uint revision) => unchecked(revision + 1);
        public static bool NeedsApply(uint incoming, uint applied) => unchecked((int)(incoming - applied)) > 0;
    }

    public sealed class CommandRateLimiter
    {
        private const double Capacity = 40, RefillPerSecond = 30;
        private double tokens = Capacity;
        private double previous = double.NaN;
        public bool TryConsume(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) return false;
            if (!double.IsNaN(previous)) tokens = Math.Min(Capacity, tokens + Math.Max(0, now - previous) * RefillPerSecond);
            previous = double.IsNaN(previous) ? now : Math.Max(previous, now);
            if (tokens < 1) return false;
            tokens--;
            return true;
        }
    }
}
