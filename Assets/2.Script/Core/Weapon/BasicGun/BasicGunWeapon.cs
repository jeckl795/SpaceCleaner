using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon.Projectile;

namespace SpaceCleaner.Core.Weapon.BasicGun
{
    public class BasicGunWeapon : ProjectileWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public ProjectileSettings Projectile { get; }
            public WeaponType Type => WeaponType.BasicGun;

            public WeaponData(
                WeaponCommonData common,
                ProjectileSettings projectile)
            {
                Common = common;
                Projectile = projectile;
            }
        }

        public BasicGunWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition, definition.Projectile, 0f)
        {
        }
    }
}
