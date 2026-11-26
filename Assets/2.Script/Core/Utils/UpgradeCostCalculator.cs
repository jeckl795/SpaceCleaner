using System;

namespace SpaceCleaner.Core
{
    public static class UpgradeCostCalculator
    {
        public static long Calculate(long baseCost, long upgradeCount, double multiplier = 1.2d)
        {
            if (baseCost <= 0) throw new ArgumentOutOfRangeException(nameof(baseCost));
            if (upgradeCount < 0) throw new ArgumentOutOfRangeException(nameof(upgradeCount));

            double cost = baseCost * Math.Pow(multiplier, upgradeCount);
            if (double.IsInfinity(cost) || cost >= long.MaxValue) return long.MaxValue;
            return Math.Max(1L, (long)Math.Floor(cost));
        }
    }
}
