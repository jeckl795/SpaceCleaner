using System;
using System.Collections.Generic;
using System.Threading;
using Newtonsoft.Json;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Level;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core
{
    public class GameCore
    {
        public sealed class Configuration
        {
            public LevelData LevelData { get; }
            public PlayerData PlayerData { get; }
            public float OrbitSmoothingLevel { get; }

            public Configuration()
                : this(Level.LevelData.CreateDefault(), new PlayerData())
            {
            }

            public Configuration(LevelData levelData, PlayerData playerData, float orbitSmoothingLevel = 1f)
            {
                LevelData = levelData ?? throw new ArgumentNullException(nameof(levelData));
                PlayerData = playerData ?? throw new ArgumentNullException(nameof(playerData));
                OrbitSmoothingLevel = orbitSmoothingLevel;
            }
        }

        private const int saveVersion = 3;
        private static readonly JsonSerializerSettings saveSettings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.None,
            MissingMemberHandling = MissingMemberHandling.Error
        };
        public LevelSystem LevelSystem { get; private set; }
        public MeteorSystem MeteorSystem { get; private set; }
        public WeaponSystem WeaponSystem { get; private set; }
        public PlayerSystem PlayerSystem { get; private set; }
        public Configuration Config { get; private set; }
        internal OrbitPath OrbitPath { get; private set; }

        public event Action<MeteorDestroyedEventArgs> MeteorDestroyed;
        public event Action<CurrencyChangedEventArgs> CurrencyChanged;
        public event Action<LevelChangedEventArgs> LevelChanged;
        public event Action PrestigeCompleted;
        private bool levelAdvancePending;
        private bool isLooping;
        private bool isPrestiging;
        private bool isSpendingCurrency;
        private OfflineRewardResult simulationResult;

        internal bool IsPrestiging => isPrestiging;
        public bool IsSimulating => simulationResult != null;
        public bool IsPrestigeLevelReached => LevelSystem.CurrentLevel >= 3;
        public bool CanPrestige => IsPrestigeLevelReached && !isLooping && !isPrestiging &&
            !isSpendingCurrency && !IsSimulating &&
            !MeteorSystem.IsProcessingDamage && !WeaponSystem.IsBusy &&
            !PlayerSystem.PlayerInstance.IsUpgrading;

        public GameCore(Configuration configuration)
        {
            Config = configuration ?? throw new ArgumentNullException(nameof(configuration));
            OrbitPath = new OrbitPath(configuration.OrbitSmoothingLevel);
            LevelSystem = new LevelSystem(this, configuration.LevelData);
            PlayerSystem = new PlayerSystem(this, configuration.PlayerData);
            MeteorSystem = new MeteorSystem(this);
            WeaponSystem = new WeaponSystem(this);
            WeaponSystem.Initialize(PlayerSystem.PlayerInstance, LevelSystem.LevelData.WeaponDatas);
            PlayerSystem.PlayerInstance.GravityUpgraded += OnGravityUpgraded;
        }

        public string CreateSaveJson(DateTimeOffset utcNow)
        {
            if (isLooping || isPrestiging || isSpendingCurrency || IsSimulating ||
                MeteorSystem.IsProcessingDamage || WeaponSystem.IsBusy ||
                PlayerSystem.PlayerInstance.IsUpgrading)
                throw new InvalidOperationException("Cannot save while GameCore is updating.");

            var data = new GameSaveData
            {
                Version = saveVersion,
                SavedAtUtcTicks = utcNow.UtcDateTime.Ticks,
                Level = LevelSystem.CurrentLevel,
                Player = PlayerSystem.PlayerInstance.CaptureSaveData(),
                Meteors = MeteorSystem.CaptureSaveData(),
                Weapons = WeaponSystem.CaptureSaveData()
            };
            return JsonConvert.SerializeObject(data, saveSettings);
        }

        public static GameCore CreateSimulator(Configuration configuration, string json, out DateTimeOffset savedAtUtc)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Save data is empty.", nameof(json));
            var data = JsonConvert.DeserializeObject<GameSaveData>(json, saveSettings);
            if (data == null || data.Version != saveVersion)
                throw new JsonSerializationException("Unsupported or empty save data.");

            savedAtUtc = new DateTimeOffset(data.SavedAtUtcTicks, TimeSpan.Zero);
            var core = new GameCore(configuration);
            core.LevelSystem.RestoreLevel(data.Level);
            core.PlayerSystem.PlayerInstance.RestoreSaveData(data.Player);
            core.MeteorSystem.LoadLevelData(core.LevelSystem.LevelData);
            core.MeteorSystem.RestoreSaveData(data.Meteors);
            core.levelAdvancePending = core.MeteorSystem.RemainingMeteorCount == 0;
            core.WeaponSystem.RestoreSaveData(data.Weapons);
            return core;
        }

        public void Loop(float deltaTime)
        {
            if (isLooping || isPrestiging || isSpendingCurrency ||
                MeteorSystem.IsProcessingDamage ||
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

        public OfflineRewardResult Simulate(double elapsedSeconds)
        {
            return Simulate(elapsedSeconds, CancellationToken.None);
        }

        internal OfflineRewardResult Simulate(
            double elapsedSeconds,
            CancellationToken cancellationToken)
        {
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0d)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            cancellationToken.ThrowIfCancellationRequested();
            string snapshot = CreateSaveJson(DateTimeOffset.UtcNow);
            cancellationToken.ThrowIfCancellationRequested();
            DateTimeOffset savedAt;
            GameCore simulator = CreateSimulator(Config, snapshot, out savedAt);
            return simulator.RunSimulation(elapsedSeconds, cancellationToken);
        }

        internal OfflineRewardResult RunSimulation(
            double elapsedSeconds,
            CancellationToken cancellationToken)
        {
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0d)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            if (isLooping || isPrestiging || isSpendingCurrency || IsSimulating ||
                MeteorSystem.IsProcessingDamage || WeaponSystem.IsBusy ||
                PlayerSystem.PlayerInstance.IsUpgrading)
                throw new InvalidOperationException("GameCore is already updating.");

            var result = new OfflineRewardResult
            {
                Core = this,
                ElapsedSeconds = Math.Min(elapsedSeconds, 8d * 60d * 60d),
                StartLevel = LevelSystem.CurrentLevel
            };
            double remaining = result.ElapsedSeconds;
            simulationResult = result;
            try
            {
                while (remaining > 0d)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (levelAdvancePending) AdvanceToNextLevel();
                    long level = LevelSystem.CurrentLevel;
                    double beforeDamage = WeaponSystem.GetEffectiveDamage();
                    double sample = Math.Min(300d, remaining);
                    double simulated = SimulateOffline(sample, true, cancellationToken);
                    remaining = Math.Max(0d, remaining - simulated);
                    double damage = WeaponSystem.GetEffectiveDamage() - beforeDamage;
                    double dps = damage / simulated;
                    double health = 0d;
                    bool completed = LevelSystem.CurrentLevel != level;
                    if (!completed)
                    {
                        for (int i = 0; i < MeteorSystem.Meteors.Count; i++)
                            health += MeteorSystem.Meteors[i].CurHP;
                    }
                    if (completed || remaining <= 0d) continue;

                    if (dps <= 0d || level == long.MaxValue || health / dps > remaining)
                    {
                        SimulateOffline(remaining, false, cancellationToken);
                        remaining = 0d;
                        break;
                    }

                    double skipped = health / dps;
                    remaining = Math.Max(0d, remaining - skipped);
                    while (MeteorSystem.Meteors.Count > 0)
                    {
                        MeteorInstance meteor = MeteorSystem.Meteors[0];
                        MeteorSystem.DamageMeteor(meteor.Id, meteor.CurHP);
                    }
                    if (levelAdvancePending) AdvanceToNextLevel();
                }
                result.EndLevel = LevelSystem.CurrentLevel;
            }
            finally
            {
                simulationResult = null;
                WeaponSystem.ResetDps();
            }
            return result;
        }

        private double SimulateOffline(
            double seconds,
            bool stopAtLevelChange,
            CancellationToken cancellationToken)
        {
            const double step = 1d / 20d;
            long startLevel = LevelSystem.CurrentLevel;
            int steps = (int)Math.Floor(seconds / step);
            double simulated = 0d;
            for (int i = 0; i < steps; i++)
            {
                if ((i & 255) == 0) cancellationToken.ThrowIfCancellationRequested();
                Loop((float)step);
                simulated += step;
                if (stopAtLevelChange && LevelSystem.CurrentLevel != startLevel) return simulated;
            }
            double remainder = seconds - steps * step;
            if (remainder > 0d)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Loop((float)remainder);
                simulated += remainder;
            }
            return Math.Min(seconds, simulated);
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

            if (isPrestiging || isSpendingCurrency || IsSimulating) return false;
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

        internal void OnMeteorDestroyed(MeteorInstance meteor)
        {
            long previousBalance = PlayerSystem.PlayerInstance.Currency;
            PlayerSystem.PlayerInstance.EarnCurrency(meteor.CurrencyReward);

            if (IsSimulating)
            {
                long earned = PlayerSystem.PlayerInstance.Currency - previousBalance;
                simulationResult.CurrencyReward = simulationResult.CurrencyReward > long.MaxValue - earned
                    ? long.MaxValue : simulationResult.CurrencyReward + earned;
                if (simulationResult.DestroyedMeteorCount < long.MaxValue) simulationResult.DestroyedMeteorCount++;
            }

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
            MeteorData firstMeteor = LevelSystem.LevelData.GetMeteor(0);
            LevelChanged?.Invoke(new LevelChangedEventArgs(
                LevelSystem.CurrentLevel,
                MeteorSystem.MeteorCount,
                firstMeteor.MaxHP,
                firstMeteor.CurrencyReward));
        }
    }
}
