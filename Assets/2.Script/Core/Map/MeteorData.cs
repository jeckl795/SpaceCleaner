namespace SpaceCleaner.Core.Map
{
    public class MeteorData
    {
        public int Id { get; private set; }
        public float OrbitRadius { get; private set; }
        public double InitialAngleRadians { get; private set; }
        public double AngularSpeedRadiansPerSecond { get; private set; }
        public int MaxHP { get; private set; }
        public long CurrencyReward { get; private set; }

        public MeteorData(
            int id,
            float orbitRadius,
            double initialAngleRadians,
            double angularSpeedRadiansPerSecond,
            int maxHealth,
            long currencyReward)
        {
            Id = id;
            OrbitRadius = orbitRadius;
            InitialAngleRadians = initialAngleRadians;
            AngularSpeedRadiansPerSecond = angularSpeedRadiansPerSecond;
            MaxHP = maxHealth;
            CurrencyReward = currencyReward;
        }
    }
}
