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

    public class LevelData
    {
        public Position2D GravityFieldPosition { get; private set; }
        public MeteorData[] Meteors { get; private set; }
        public IWeaponData[] WeaponDatas { get; private set; }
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
            GravityFieldPosition = gravityFieldPosition;
            Meteors = meteors;
            WeaponDatas = weaponDatas;
        }

        public MeteorData GetMeteor(int index) => Meteors[index];

        public IWeaponData GetWeaponData(int index) => WeaponDatas[index];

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
            const double fullRotation = Math.PI * 2d;
            var meteors = new MeteorData[settings.MeteorCount];
            var random = new Random(settings.RandomSeed);

            for (int i = 0; i < settings.MeteorCount; i++)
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
                    settings.MaxHealth,
                    settings.CurrencyReward);
            }

            return new LevelData(gravityFieldPosition, meteors, weaponDatas);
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
