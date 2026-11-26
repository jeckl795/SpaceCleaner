using System;

namespace SpaceCleaner.Core
{
    public static class UpgradeCostCalculator
    {
        public static long Calculate(long baseCost, long upgradeCount)
        {
            if (baseCost <= 0) throw new ArgumentOutOfRangeException(nameof(baseCost));
            if (upgradeCount < 0) throw new ArgumentOutOfRangeException(nameof(upgradeCount));

            double cost = baseCost * Math.Pow(1.2d, upgradeCount);
            if (double.IsInfinity(cost) || cost >= long.MaxValue) return long.MaxValue;
            return Math.Max(1L, (long)Math.Floor(cost));
        }
    }
}
