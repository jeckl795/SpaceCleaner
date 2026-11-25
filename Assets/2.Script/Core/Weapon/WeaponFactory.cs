using SpaceCleaner.Core.Weapon.Area;
using SpaceCleaner.Core.Weapon.Deploy;
using SpaceCleaner.Core.Weapon.Lightning;
using SpaceCleaner.Core.Weapon.Missile;
using SpaceCleaner.Core.Weapon.Projectile;
using SpaceCleaner.Core.Weapon.BasicGun;
using SpaceCleaner.Core.Weapon.Boomerang;
using SpaceCleaner.Core.Weapon.Echo;
using SpaceCleaner.Core.Weapon.OrbitalBlade;
using SpaceCleaner.Core.Weapon.Railgun;
using SpaceCleaner.Core.Weapon.Ricochet;
using SpaceCleaner.Core.Weapon.Scatter;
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
                case WeaponType.OrbitalBlade:
                    return new OrbitalBladeWeapon(
                        gameCore,
                        player,
                        (OrbitalBladeWeapon.WeaponData)definition);
                case WeaponType.Boomerang:
                    return new BoomerangWeapon(
                        gameCore,
                        player,
                        (BoomerangWeapon.WeaponData)definition);
                case WeaponType.Railgun:
                    return new RailgunWeapon(
                        gameCore,
                        player,
                        (RailgunWeapon.WeaponData)definition);
                case WeaponType.Scatter:
                    return new ScatterWeapon(
                        gameCore,
                        player,
                        (ScatterWeapon.WeaponData)definition);
                case WeaponType.Ricochet:
                    return new RicochetWeapon(
                        gameCore,
                        player,
                        (RicochetWeapon.WeaponData)definition);
                case WeaponType.Echo:
                    return new EchoWeapon(
                        gameCore,
                        player,
                        (EchoWeapon.WeaponData)definition);
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(definition.Type));
            }
        }
    }
}
