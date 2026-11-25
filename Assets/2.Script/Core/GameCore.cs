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
        private bool levelAdvancePending;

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
            MeteorSystem = new MeteorSystem(this);
            WeaponSystem = new WeaponSystem(this);
            PlayerSystem = new PlayerSystem(this, playerData);
            WeaponSystem.Initialize(PlayerSystem.PlayerInstance, LevelSystem.LevelData.WeaponDatas);
            MeteorSystem.MeteorDestroyed += OnMeteorDestroyed;
        }

        public void Loop(float deltaTime)
        {
            if (levelAdvancePending) AdvanceToNextLevel();

            MeteorSystem.Loop(deltaTime);
            PlayerSystem.Loop(deltaTime);
            WeaponSystem.Loop(deltaTime);

            if (levelAdvancePending) AdvanceToNextLevel();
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

            PlayerInstance player = PlayerSystem.PlayerInstance;
            long previousBalance = player.Currency;
            if (!player.TrySpendCurrency(amount)) return false;

            CurrencyChanged?.Invoke(new CurrencyChangedEventArgs(previousBalance, player.Currency));
            return true;
        }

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
            MeteorInstance firstMeteor = MeteorSystem.GetMeteor(0);
            LevelChanged?.Invoke(new LevelChangedEventArgs(
                LevelSystem.CurrentLevel,
                MeteorSystem.MeteorCount,
                firstMeteor.MaxHP,
                firstMeteor.CurrencyReward));
        }
    }
}
