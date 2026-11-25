using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Railgun;
using UnityEngine;

[CreateAssetMenu(fileName = "RailgunWeapon", menuName = "Space Cleaner/Weapons/Railgun")]
public sealed class RailgunWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Railgun;

    [Header("Railgun")]
    [SerializeField] private float range = 14f;
    [SerializeField, Min(0.01f)] private float beamLength = 14f;
    [SerializeField] private float beamRadius = 0.25f;

    public override IWeaponData ToWeaponData()
    {
        return new RailgunWeapon.WeaponData(
            CreateCommonData(),
            range,
            beamLength,
            beamRadius);
    }
}
