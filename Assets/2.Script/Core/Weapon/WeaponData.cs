namespace SpaceCleaner.Core.Weapon
{
    public enum WeaponType
    {
        BasicGun,
        Missile,
        Lightning,
        Deployable,
        Area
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
        public int Damage { get; }

        public WeaponCommonData(WeaponType type, string displayName, float delay, int damage)
        {
            Id = WeaponIds.GetId(type);
            DisplayName = displayName;
            Delay = delay;
            Damage = damage;
        }
    }
}
