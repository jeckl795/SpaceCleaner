using System;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Weapon;

namespace SpaceCleaner.Core.Level
{
    public readonly struct MeteorGenerationSettings
    {
        public int MeteorCount { get; }
        public float MinOrbitRadius { get; }
        public float MaxOrbitRadius { get; }
        public double MinAngularSpeed { get; }
        public double MaxAngularSpeed { get; }
        public int RandomSeed { get; }
        public int MaxHealth { get; }
        public long CurrencyReward { get; }

        public MeteorGenerationSettings(
            int meteorCount,
            float minOrbitRadius,
            float maxOrbitRadius,
            double minAngularSpeed,
            double maxAngularSpeed,
            int randomSeed,
            int maxHealth,
            long currencyReward)
        {
            MeteorCount = meteorCount;
            MinOrbitRadius = minOrbitRadius;
            MaxOrbitRadius = maxOrbitRadius;
            MinAngularSpeed = minAngularSpeed;
            MaxAngularSpeed = maxAngularSpeed;
            RandomSeed = randomSeed;
            MaxHealth = maxHealth;
            CurrencyReward = currencyReward;
        }
    }

    public readonly struct LevelProgressionSettings
    {
        public float MeteorCountGrowthRate { get; }
        public int MaxMeteorCount { get; }
        public float HealthCoefficient { get; }
        public double CurrencyRewardGrowthRate { get; }

        public LevelProgressionSettings(
            float meteorCountGrowthRate,
            int maxMeteorCount,
            float healthCoefficient,
            double currencyRewardGrowthRate)
        {
            MeteorCountGrowthRate = meteorCountGrowthRate;
            MaxMeteorCount = maxMeteorCount;
            HealthCoefficient = healthCoefficient;
            CurrencyRewardGrowthRate = currencyRewardGrowthRate;
        }

        public static LevelProgressionSettings CreateDefault(int baseMeteorCount)
        {
            int maxMeteorCount = baseMeteorCount > int.MaxValue / 2
                ? int.MaxValue
                : baseMeteorCount * 2;
            return new LevelProgressionSettings(0.01f, maxMeteorCount, 1f, 1.2d);
        }
    }

    public class LevelData
    {
        public Position2D GravityFieldPosition { get; private set; }
        public MeteorData[] Meteors { get; private set; }
        public IWeaponData[] WeaponDatas { get; private set; }
        public MeteorGenerationSettings BaseGenerationSettings { get; private set; }
        public LevelProgressionSettings ProgressionSettings { get; private set; }
        public long LevelNumber { get; private set; }
        public int MeteorCount => Meteors.Length;

        public LevelData(Position2D gravityFieldPosition, MeteorData[] meteors)
            : this(
                gravityFieldPosition,
                meteors,
                new[] { CreateBasicWeaponData() })
        {
        }

        public LevelData(
            Position2D gravityFieldPosition,
            MeteorData[] meteors,
            IWeaponData[] weaponDatas)
        {
            if (meteors == null || meteors.Length == 0)
            {
                throw new ArgumentException("A level must contain at least one meteor.", nameof(meteors));
            }

            GravityFieldPosition = gravityFieldPosition;
            Meteors = meteors;
            WeaponDatas = weaponDatas;
            BaseGenerationSettings = CreateBaseSettings(meteors);
            ProgressionSettings = LevelProgressionSettings.CreateDefault(meteors.Length);
            LevelNumber = 1;
        }

        private LevelData(
            Position2D gravityFieldPosition,
            MeteorData[] meteors,
            IWeaponData[] weaponDatas,
            MeteorGenerationSettings baseGenerationSettings,
            LevelProgressionSettings progressionSettings,
            long levelNumber)
        {
            GravityFieldPosition = gravityFieldPosition;
            Meteors = meteors;
            WeaponDatas = weaponDatas;
            BaseGenerationSettings = baseGenerationSettings;
            ProgressionSettings = progressionSettings;
            LevelNumber = levelNumber;
        }

        public MeteorData GetMeteor(int index) => Meteors[index];

        public IWeaponData GetWeaponData(int index) => WeaponDatas[index];

        public LevelData GenerateForLevel(long levelNumber)
        {
            return CreateGenerated(
                GravityFieldPosition,
                BaseGenerationSettings,
                WeaponDatas,
                ProgressionSettings,
                levelNumber);
        }

        public static LevelData CreateDefault()
        {
            return CreateDefault(new[] { CreateBasicWeaponData() });
        }

        public static LevelData CreateDefault(IWeaponData[] weaponDatas)
        {
            var random = new Random();
            return CreateGenerated(
                new Position2D(0f, 0f),
                new MeteorGenerationSettings(500, 5f, 15f, 0.03d, 0.08d, random.Next(), 10, 1),
                weaponDatas);
        }

        public static LevelData CreateGenerated(
            Position2D gravityFieldPosition,
            MeteorGenerationSettings settings,
            IWeaponData[] weaponDatas)
        {
            return CreateGenerated(
                gravityFieldPosition,
                settings,
                weaponDatas,
                LevelProgressionSettings.CreateDefault(settings.MeteorCount),
                1);
        }

        public static LevelData CreateGenerated(
            Position2D gravityFieldPosition,
            MeteorGenerationSettings settings,
            IWeaponData[] weaponDatas,
            LevelProgressionSettings progressionSettings,
            long levelNumber)
        {
            ValidateGenerationSettings(
                gravityFieldPosition,
                settings,
                progressionSettings,
                levelNumber);

            int meteorCount = CalculateMeteorCount(settings.MeteorCount, progressionSettings, levelNumber);
            int maxHealth = CalculateMaxHealth(settings.MaxHealth, progressionSettings, levelNumber);
            long currencyReward = CalculateCurrencyReward(
                settings.CurrencyReward,
                progressionSettings.CurrencyRewardGrowthRate,
                levelNumber);
            const double fullRotation = Math.PI * 2d;
            var meteors = new MeteorData[meteorCount];
            var random = new Random(GetLevelSeed(settings.RandomSeed, levelNumber));

            for (int i = 0; i < meteorCount; i++)
            {
                float orbitRadius = settings.MinOrbitRadius +
                    (float)(random.NextDouble() * (settings.MaxOrbitRadius - settings.MinOrbitRadius));
                double initialAngle = fullRotation * random.NextDouble();
                double angularSpeed = settings.MinAngularSpeed +
                    random.NextDouble() * (settings.MaxAngularSpeed - settings.MinAngularSpeed);

                meteors[i] = new MeteorData(
                    i,
                    orbitRadius,
                    initialAngle,
                    angularSpeed,
                    maxHealth,
                    currencyReward);
            }

            return new LevelData(
                gravityFieldPosition,
                meteors,
                weaponDatas,
                settings,
                progressionSettings,
                levelNumber);
        }

        private static MeteorGenerationSettings CreateBaseSettings(MeteorData[] meteors)
        {
            float minOrbitRadius = meteors[0].OrbitRadius;
            float maxOrbitRadius = minOrbitRadius;
            int maxHealth = meteors[0].MaxHP;
            long currencyReward = meteors[0].CurrencyReward;

            for (int i = 1; i < meteors.Length; i++)
            {
                minOrbitRadius = Math.Min(minOrbitRadius, meteors[i].OrbitRadius);
                maxOrbitRadius = Math.Max(maxOrbitRadius, meteors[i].OrbitRadius);
            }

            return new MeteorGenerationSettings(
                meteors.Length,
                minOrbitRadius,
                maxOrbitRadius,
                0.03d,
                0.08d,
                0,
                maxHealth,
                currencyReward);
        }

        private static void ValidateGenerationSettings(
            Position2D gravityFieldPosition,
            MeteorGenerationSettings settings,
            LevelProgressionSettings progressionSettings,
            long levelNumber)
        {
            if (!IsFinite(gravityFieldPosition.X) || !IsFinite(gravityFieldPosition.Y))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(gravityFieldPosition),
                    "Gravity field position must contain finite values.");
            }

            if (settings.MeteorCount <= 0 ||
                settings.MaxHealth <= 0 ||
                settings.CurrencyReward < 0 ||
                !IsFinite(settings.MinOrbitRadius) ||
                !IsFinite(settings.MaxOrbitRadius) ||
                settings.MinOrbitRadius < 0f ||
                settings.MaxOrbitRadius < settings.MinOrbitRadius ||
                !IsFinite(settings.MinAngularSpeed) ||
                !IsFinite(settings.MaxAngularSpeed) ||
                settings.MaxAngularSpeed < settings.MinAngularSpeed ||
                progressionSettings.MaxMeteorCount < settings.MeteorCount ||
                levelNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(settings), "Invalid level generation settings.");
            }

            if (float.IsNaN(progressionSettings.MeteorCountGrowthRate) ||
                float.IsInfinity(progressionSettings.MeteorCountGrowthRate) ||
                progressionSettings.MeteorCountGrowthRate < 0f ||
                float.IsNaN(progressionSettings.HealthCoefficient) ||
                float.IsInfinity(progressionSettings.HealthCoefficient) ||
                progressionSettings.HealthCoefficient <= 0f ||
                double.IsNaN(progressionSettings.CurrencyRewardGrowthRate) ||
                double.IsInfinity(progressionSettings.CurrencyRewardGrowthRate) ||
                progressionSettings.CurrencyRewardGrowthRate < 1d)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(progressionSettings),
                    "Level progression rates must be finite and non-decreasing.");
            }
        }

        private static int CalculateMeteorCount(
            int baseMeteorCount,
            LevelProgressionSettings progressionSettings,
            long levelNumber)
        {
            double count = baseMeteorCount *
                (1d + progressionSettings.MeteorCountGrowthRate * (levelNumber - 1L));
            if (count >= progressionSettings.MaxMeteorCount)
            {
                return progressionSettings.MaxMeteorCount;
            }

            return Math.Max(baseMeteorCount, (int)Math.Floor(count));
        }

        private static int CalculateMaxHealth(
            int baseHealth,
            LevelProgressionSettings progressionSettings,
            long levelNumber)
        {
            double health = baseHealth *
                (double)levelNumber *
                progressionSettings.HealthCoefficient *
                Math.Pow(2d, BaseWeapon.GetPowerUpLevel(levelNumber));
            if (double.IsInfinity(health) || health >= int.MaxValue) return int.MaxValue;
            return Math.Max(1, (int)Math.Floor(health));
        }

        private static long CalculateCurrencyReward(
            long baseReward,
            double growthRate,
            long levelNumber)
        {
            double reward = baseReward * Math.Pow(growthRate, levelNumber - 1L);
            if (double.IsInfinity(reward) || reward >= long.MaxValue) return long.MaxValue;
            return Math.Max(0L, (long)Math.Floor(reward));
        }

        private static int GetLevelSeed(int baseSeed, long levelNumber)
        {
            const long seedRange = int.MaxValue;
            long levelOffset = ((levelNumber - 1L) % seedRange) * 397L;
            long positiveBaseSeed = (long)baseSeed & 0x7fffffffL;
            return (int)((positiveBaseSeed + levelOffset) % seedRange);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static IWeaponData CreateBasicWeaponData()
        {
            return new SpaceCleaner.Core.Weapon.BasicGun.BasicGunWeapon.WeaponData(
                new WeaponCommonData(WeaponType.BasicGun, "Basic Gun", 1f, 20L, 2.9f),
                new SpaceCleaner.Core.Weapon.Projectile.ProjectileWeapon.ProjectileSettings(
                    1f,
                    20f));
        }
    }
}
