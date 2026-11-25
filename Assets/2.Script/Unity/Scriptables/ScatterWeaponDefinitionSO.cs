using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Scatter;
using UnityEngine;

[CreateAssetMenu(fileName = "ScatterWeapon", menuName = "Space Cleaner/Weapons/Scatter")]
public sealed class ScatterWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Scatter;

    [Header("Scatter")]
    [SerializeField] private float range = 4.2f;
    [SerializeField, Range(0f, 360f)] private float spreadAngleDegrees = 90f;
    [SerializeField, Min(1)] private int pelletCount = 4;

    public override IWeaponData ToWeaponData()
    {
        return new ScatterWeapon.WeaponData(
            CreateCommonData(),
            range,
            spreadAngleDegrees,
            pelletCount);
    }
}
