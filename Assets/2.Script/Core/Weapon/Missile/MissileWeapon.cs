using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon.Projectile;

namespace SpaceCleaner.Core.Weapon.Missile
{
    public class MissileWeapon : ProjectileWeapon
    {
        public readonly struct WeaponData : IWeaponData
        {
            public WeaponCommonData Common { get; }
            public ProjectileWeapon.ProjectileSettings Projectile { get; }
            public float ExplosionRadius { get; }
            public WeaponType Type => WeaponType.Missile;

            public WeaponData(
                WeaponCommonData common,
                ProjectileWeapon.ProjectileSettings projectile,
                float explosionRadius)
            {
                Common = common;
                Projectile = projectile;
                ExplosionRadius = explosionRadius;
            }
        }

        protected override bool ContinueAfterTargetDestroyed => true;

        public MissileWeapon(GameCore gameCore, PlayerInstance player, WeaponData definition)
            : base(gameCore, player, definition, definition.Projectile, definition.ExplosionRadius)
        {
        }
    }
}
