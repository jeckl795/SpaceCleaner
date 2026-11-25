using System;

namespace SpaceCleaner.Core.Events
{
    public class PlayerAttackEventArgs : EventArgs
    {
        public int MeteorId { get; private set; }
        public string WeaponId { get; private set; }
        public Position2D PlayerPosition { get; private set; }
        public Position2D MeteorPosition { get; private set; }

        public PlayerAttackEventArgs(
            int meteorId,
            Position2D playerPosition,
            Position2D meteorPosition,
            string weaponId)
        {
            MeteorId = meteorId;
            WeaponId = weaponId;
            PlayerPosition = playerPosition;
            MeteorPosition = meteorPosition;
        }
    }

    public class MeteorDestroyedEventArgs : EventArgs
    {
        public int MeteorId { get; private set; }
        public Position2D Position { get; private set; }
        public long CurrencyReward { get; private set; }
        public long CurrencyBalance { get; private set; }

        public MeteorDestroyedEventArgs(int meteorId, Position2D position, long currencyReward, long currencyBalance)
        {
            MeteorId = meteorId;
            Position = position;
            CurrencyReward = currencyReward;
            CurrencyBalance = currencyBalance;
        }
    }

    public class CurrencyChangedEventArgs : EventArgs
    {
        public long PreviousBalance { get; private set; }
        public long CurrentBalance { get; private set; }

        public CurrencyChangedEventArgs(long previousBalance, long currentBalance)
        {
            PreviousBalance = previousBalance;
            CurrentBalance = currentBalance;
        }
    }

    public class LevelChangedEventArgs : EventArgs
    {
        public long LevelNumber { get; private set; }
        public int MeteorCount { get; private set; }
        public int MeteorMaxHealth { get; private set; }
        public long MeteorCurrencyReward { get; private set; }

        public LevelChangedEventArgs(
            long levelNumber,
            int meteorCount,
            int meteorMaxHealth,
            long meteorCurrencyReward)
        {
            LevelNumber = levelNumber;
            MeteorCount = meteorCount;
            MeteorMaxHealth = meteorMaxHealth;
            MeteorCurrencyReward = meteorCurrencyReward;
        }
    }
}
