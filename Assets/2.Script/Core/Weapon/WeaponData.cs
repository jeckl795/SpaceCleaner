namespace SpaceCleaner.Core.Weapon
{
    public enum WeaponType
    {
        BasicGun,
        Missile,
        Lightning,
        Deployable,
        Area,
        OrbitalBlade,
        Boomerang,
        Railgun,
        Scatter,
        Ricochet,
        Echo
    }

    public interface IWeaponData
    {
        WeaponCommonData Common { get; }
        WeaponType Type { get; }
    }

    public static class WeaponIds
    {
        public static string GetId(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.BasicGun:
                    return "basic-gun";
                case WeaponType.Missile:
                    return "missile";
                case WeaponType.Lightning:
                    return "lightning";
                case WeaponType.Deployable:
                    return "deployable";
                case WeaponType.Area:
                    return "area";
                case WeaponType.OrbitalBlade:
                    return "orbital-blade";
                case WeaponType.Boomerang:
                    return "boomerang";
                case WeaponType.Railgun:
                    return "railgun";
                case WeaponType.Scatter:
                    return "scatter";
                case WeaponType.Ricochet:
                    return "ricochet";
                case WeaponType.Echo:
                    return "echo";
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }

    public readonly struct WeaponCommonData
    {
        public string Id { get; }
        public string DisplayName { get; }
        public float Delay { get; }
        public long BaseUpgradeCost { get; }
        public float DamageCoefficient { get; }

        public WeaponCommonData(
            WeaponType type,
            string displayName,
            float delay,
            long baseUpgradeCost,
            float damageCoefficient)
        {
            Id = WeaponIds.GetId(type);
            DisplayName = displayName;
            Delay = delay;
            BaseUpgradeCost = baseUpgradeCost;
            DamageCoefficient = damageCoefficient;
        }
    }
}
