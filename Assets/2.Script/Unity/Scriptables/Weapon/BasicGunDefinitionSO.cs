using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.BasicGun;
using SpaceCleaner.Core.Weapon.Projectile;
using UnityEngine;

[CreateAssetMenu(fileName = "BasicGun", menuName = "Space Cleaner/Weapons/Basic Gun")]
public sealed class BasicGunDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.BasicGun;

    [Header("Projectile Balance")]
    [SerializeField] private float range = 1f;
    [SerializeField] private float projectileSpeed = 20f;

    public override IWeaponData ToWeaponData()
    {
        var projectile = new ProjectileWeapon.ProjectileSettings(
            range,
            projectileSpeed);

        return new BasicGunWeapon.WeaponData(CreateCommonData(), projectile);
    }
}
