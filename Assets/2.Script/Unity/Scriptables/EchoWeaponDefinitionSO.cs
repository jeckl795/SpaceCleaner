using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Echo;
using UnityEngine;

[CreateAssetMenu(fileName = "EchoWeapon", menuName = "Space Cleaner/Weapons/Echo")]
public sealed class EchoWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Echo;

    [Header("Echo Charge")]
    [SerializeField] private float range = 12f;
    [SerializeField] private float echoDelay = 1.2f;
    [SerializeField] private float explosionRadius = 2.2f;

    public override IWeaponData ToWeaponData()
    {
        return new EchoWeapon.WeaponData(
            CreateCommonData(),
            range,
            echoDelay,
            explosionRadius);
    }
}
