using SpaceCleaner.Core.Weapon.Area;
using SpaceCleaner.Core.Weapon.Deploy;
using SpaceCleaner.Core.Weapon.Lightning;
using SpaceCleaner.Core.Weapon.Missile;
using SpaceCleaner.Core.Weapon.Projectile;
using SpaceCleaner.Core.Weapon.BasicGun;
using SpaceCleaner.Core.Player;

namespace SpaceCleaner.Core.Weapon
{
    public static class WeaponFactory
    {
        public static BaseWeapon Create(GameCore gameCore, PlayerInstance player, IWeaponData definition)
        {
            switch (definition.Type)
            {
                case WeaponType.BasicGun:
                    return new BasicGunWeapon(
                        gameCore,
                        player,
                        (BasicGunWeapon.WeaponData)definition);
                case WeaponType.Missile:
                    return new MissileWeapon(
                        gameCore,
                        player,
                        (MissileWeapon.WeaponData)definition);
                case WeaponType.Lightning:
                    return new LightningWeapon(
                        gameCore,
                        player,
                        (LightningWeapon.WeaponData)definition);
                case WeaponType.Deployable:
                    return new DeployWeapon(
                        gameCore,
                        player,
                        (DeployWeapon.WeaponData)definition);
                case WeaponType.Area:
                    return new AreaWeapon(
                        gameCore,
                        player,
                        (AreaWeapon.WeaponData)definition);
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(definition.Type));
            }
        }
    }
}
