using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Lightning;
using UnityEngine;

[CreateAssetMenu(fileName = "LightningWeapon", menuName = "Space Cleaner/Weapons/Lightning")]
public sealed class LightningWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Lightning;

    [Header("Targeting")]
    [SerializeField] private float range = 1f;

    [Header("Chain Lightning")]
    [SerializeField] private int chainBranches;
    [SerializeField] private float chainRange;
    [SerializeField] private int maxChainTransfers;
    [SerializeField] private float explosionRadius;

    public override IWeaponData ToWeaponData()
    {
        return new LightningWeapon.WeaponData(
            CreateCommonData(),
            range,
            chainBranches,
            chainRange,
            maxChainTransfers,
            explosionRadius);
    }
}
