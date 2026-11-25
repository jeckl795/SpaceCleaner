using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Area;
using UnityEngine;

[CreateAssetMenu(fileName = "AreaWeapon", menuName = "Space Cleaner/Weapons/Area")]
public sealed class AreaWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Area;

    [Header("Area Attack")]
    [SerializeField] private float areaRadius = 1f;
    [SerializeField] private float explosionRadius;

    public override IWeaponData ToWeaponData()
    {
        return new AreaWeapon.WeaponData(
            CreateCommonData(),
            areaRadius,
            explosionRadius);
    }
}
