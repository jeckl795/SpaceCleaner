using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Missile;
using SpaceCleaner.Core.Weapon.Projectile;
using UnityEngine;

[CreateAssetMenu(fileName = "Missile", menuName = "Space Cleaner/Weapons/Missile")]
public sealed class MissileDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Missile;

    [Header("Missile Balance")]
    [SerializeField] private float range = 1f;
    [SerializeField] private float projectileSpeed = 12f;
    [SerializeField] private float explosionRadius = 3f;

    public override IWeaponData ToWeaponData()
    {
        var projectile = new ProjectileWeapon.ProjectileSettings(
            range,
            projectileSpeed);

        return new MissileWeapon.WeaponData(
            CreateCommonData(),
            projectile,
            explosionRadius);
    }
}
