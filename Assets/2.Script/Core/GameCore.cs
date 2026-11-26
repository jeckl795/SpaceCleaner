using System;
using System.Collections.Generic;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Level;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core
{
    public class GameCore
    {
        public LevelSystem LevelSystem { get; private set; }
        public MeteorSystem MeteorSystem { get; private set; }
        public WeaponSystem WeaponSystem { get; private set; }
        public PlayerSystem PlayerSystem { get; private set; }

        public event Action<MeteorDestroyedEventArgs> MeteorDestroyed;
        public event Action<CurrencyChangedEventArgs> CurrencyChanged;
        public event Action<LevelChangedEventArgs> LevelChanged;
        public event Action PrestigeCompleted;
        private bool levelAdvancePending;
        private bool isLooping;
        private bool isPrestiging;
        private bool isSpendingCurrency;

        internal bool IsPrestiging => isPrestiging;
        public bool CanPrestige => LevelSystem.CurrentLevel >= 3 && !isLooping && !isPrestiging &&
            !isSpendingCurrency && !MeteorSystem.IsProcessingDamage && !WeaponSystem.IsBusy &&
            !PlayerSystem.PlayerInstance.IsUpgrading;

        public GameCore()
            : this(LevelData.CreateDefault(), new PlayerData())
        {
        }

        public GameCore(LevelData levelData)
            : this(levelData, new PlayerData())
        {
        }

        public GameCore(LevelData levelData, PlayerData playerData)
        {
            LevelSystem = new LevelSystem(this, levelData);
            PlayerSystem = new PlayerSystem(this, playerData);
            MeteorSystem = new MeteorSystem(this);
            WeaponSystem = new WeaponSystem(this);
            WeaponSystem.Initialize(PlayerSystem.PlayerInstance, LevelSystem.LevelData.WeaponDatas);
            MeteorSystem.MeteorDestroyed += OnMeteorDestroyed;
            PlayerSystem.PlayerInstance.GravityUpgraded += OnGravityUpgraded;
        }

        public void Loop(float deltaTime)
        {
            if (isLooping || isPrestiging || isSpendingCurrency || MeteorSystem.IsProcessingDamage ||
                WeaponSystem.IsBusy || PlayerSystem.PlayerInstance.IsUpgrading)
                throw new InvalidOperationException("GameCore is already updating.");
            isLooping = true;
            try
            {
                if (levelAdvancePending) AdvanceToNextLevel();

                MeteorSystem.Loop(deltaTime);
                PlayerSystem.Loop(deltaTime);
                WeaponSystem.Loop(deltaTime);

                if (levelAdvancePending) AdvanceToNextLevel();
            }
            finally
            {
                isLooping = false;
            }
        }

        public long GetPrestigeReward()
        {
            long level = LevelSystem.CurrentLevel;
            long progress = (long)(MeteorSystem.MeteorCount - MeteorSystem.RemainingMeteorCount) * 10L /
                MeteorSystem.MeteorCount;
            if (level > (long.MaxValue - progress) / 10L) return long.MaxValue;
            return level * 10L + progress;
        }

        public bool TryPrestige()
        {
            if (!CanPrestige) return false;

            isPrestiging = true;
            try
            {
                long reward = GetPrestigeReward();
                PlayerInstance player = PlayerSystem.PlayerInstance;
                long previousCurrency = player.Currency;
                levelAdvancePending = false;
                LevelSystem.ResetForPrestige();
                Position2D gravityPosition = LevelSystem.LevelData.GravityFieldPosition;
                player.ResetForPrestige(
                    new Position2D(gravityPosition.X, gravityPosition.Y - player.Data.StartOffset),
                    reward);
                MeteorSystem.LoadLevelData(LevelSystem.LevelData);
                WeaponSystem.ResetForPrestige();

                player.NotifyPrestigeReset();
                CurrencyChanged?.Invoke(new CurrencyChangedEventArgs(previousCurrency, player.Currency));
                NotifyLevelChanged();
                WeaponSystem.NotifyPrestigeReset();
                PrestigeCompleted?.Invoke();
                return true;
            }
            finally
            {
                isPrestiging = false;
            }
        }

        public bool DamageMeteor(int meteorId, int damage)
        {
            return MeteorSystem.DamageMeteor(meteorId, damage);
        }

        internal bool TrySpendCurrency(long amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Currency spending cannot be negative.");
            }

            if (isPrestiging || isSpendingCurrency) return false;
            isSpendingCurrency = true;
            try
            {
                PlayerInstance player = PlayerSystem.PlayerInstance;
                long previousBalance = player.Currency;
                if (!player.TrySpendCurrency(amount)) return false;

                CurrencyChanged?.Invoke(new CurrencyChangedEventArgs(previousBalance, player.Currency));
                return true;
            }
            finally
            {
                isSpendingCurrency = false;
            }
        }

        private void OnGravityUpgraded(PlayerInstance player) => MeteorSystem.RefreshGravity();

        private void OnMeteorDestroyed(MeteorInstance meteor)
        {
            long previousBalance = PlayerSystem.PlayerInstance.Currency;
            PlayerSystem.PlayerInstance.EarnCurrency(meteor.CurrencyReward);

            CurrencyChanged?.Invoke(new CurrencyChangedEventArgs(previousBalance, PlayerSystem.PlayerInstance.Currency));
            MeteorDestroyed?.Invoke(new MeteorDestroyedEventArgs(
                meteor.Id,
                meteor.Position,
                meteor.CurrencyReward,
                PlayerSystem.PlayerInstance.Currency));

            if (MeteorSystem.RemainingMeteorCount == 0) levelAdvancePending = true;
        }

        private void AdvanceToNextLevel()
        {
            levelAdvancePending = false;
            if (!LevelSystem.AdvanceToNextLevel()) return;

            IReadOnlyList<BaseWeapon> weapons = WeaponSystem.Weapons;
            for (int i = 0; i < weapons.Count; i++)
            {
                weapons[i].OnLevelChanged();
            }

            MeteorSystem.LoadLevelData(LevelSystem.LevelData);
            NotifyLevelChanged();
        }

        private void NotifyLevelChanged()
        {
            MeteorInstance firstMeteor = MeteorSystem.GetMeteor(0);
            LevelChanged?.Invoke(new LevelChangedEventArgs(
                LevelSystem.CurrentLevel,
                MeteorSystem.MeteorCount,
                firstMeteor.MaxHP,
                firstMeteor.CurrencyReward));
        }
    }
}
