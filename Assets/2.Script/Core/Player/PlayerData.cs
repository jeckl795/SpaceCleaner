using System;

namespace SpaceCleaner.Core.Player
{
    public class PlayerData
    {
        public float StartOffset { get; private set; }
        public float MoveSpeed { get; private set; }
        public long InitialCurrency { get; private set; }
        public float MoveSpeedCoefficient { get; private set; }
        public float GravityCoefficient { get; private set; }
        public long PrestigeUpgradeBaseCost { get; private set; }

        public PlayerData()
            : this(2f, 5f, 0)
        {
        }

        public PlayerData(float startOffset, float moveSpeed, long initialCurrency)
            : this(startOffset, moveSpeed, initialCurrency, 0.3f, 0.08f, 10L)
        {
        }

        public PlayerData(
            float startOffset,
            float moveSpeed,
            long initialCurrency,
            float moveSpeedCoefficient,
            float gravityCoefficient,
            long prestigeUpgradeBaseCost)
        {
            if (!IsFinite(startOffset) || startOffset < 0f)
                throw new ArgumentOutOfRangeException(nameof(startOffset));
            if (!IsFinite(moveSpeed) || moveSpeed <= 0f)
                throw new ArgumentOutOfRangeException(nameof(moveSpeed));
            if (initialCurrency < 0)
                throw new ArgumentOutOfRangeException(nameof(initialCurrency));
            if (!IsFinite(moveSpeedCoefficient) || moveSpeedCoefficient <= 0f ||
                (double)moveSpeed * (1d + moveSpeedCoefficient * 10d) > float.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(moveSpeedCoefficient));
            if (!IsFinite(gravityCoefficient) || gravityCoefficient <= 0f ||
                1d + gravityCoefficient * 10d > float.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(gravityCoefficient));
            if (prestigeUpgradeBaseCost <= 0)
                throw new ArgumentOutOfRangeException(nameof(prestigeUpgradeBaseCost));

            StartOffset = startOffset;
            MoveSpeed = moveSpeed;
            InitialCurrency = initialCurrency;
            MoveSpeedCoefficient = moveSpeedCoefficient;
            GravityCoefficient = gravityCoefficient;
            PrestigeUpgradeBaseCost = prestigeUpgradeBaseCost;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
