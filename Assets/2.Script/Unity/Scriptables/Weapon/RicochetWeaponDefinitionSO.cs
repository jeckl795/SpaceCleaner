using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Ricochet;
using UnityEngine;

[CreateAssetMenu(fileName = "RicochetWeapon", menuName = "Space Cleaner/Weapons/Ricochet")]
public sealed class RicochetWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Ricochet;

    [Header("Ricochet")]
    [SerializeField] private float range = 11f;
    [SerializeField] private float speed = 9f;
    [SerializeField] private float bounceRange = 5f;
    [SerializeField, Min(0)] private int maxBounces = 3;

    public override IWeaponData ToWeaponData()
    {
        return new RicochetWeapon.WeaponData(
            CreateCommonData(),
            range,
            speed,
            bounceRange,
            maxBounces);
    }
}
