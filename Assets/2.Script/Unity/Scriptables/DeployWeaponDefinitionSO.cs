using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Deploy;
using UnityEngine;

[CreateAssetMenu(fileName = "DeployWeapon", menuName = "Space Cleaner/Weapons/Deploy")]
public sealed class DeployWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Deployable;

    [Header("Deploy")]
    [SerializeField] private float range = 1f;
    [SerializeField] private float triggerRadius = 1f;
    [SerializeField] private int maxDeployables = 1;
    [SerializeField] private float explosionRadius;

    public override IWeaponData ToWeaponData()
    {
        return new DeployWeapon.WeaponData(
            CreateCommonData(),
            range,
            triggerRadius,
            maxDeployables,
            explosionRadius);
    }
}
