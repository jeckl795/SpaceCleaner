using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.Boomerang;
using UnityEngine;

[CreateAssetMenu(fileName = "BoomerangWeapon", menuName = "Space Cleaner/Weapons/Boomerang")]
public sealed class BoomerangWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.Boomerang;

    [Header("Boomerang")]
    [SerializeField] private float range = 10f;
    [SerializeField] private float speed = 8f;
    [SerializeField, Min(0f)] private float travelDistance = 8f;
    [SerializeField] private float hitRadius = 0.35f;

    public override IWeaponData ToWeaponData()
    {
        return new BoomerangWeapon.WeaponData(
            CreateCommonData(),
            range,
            speed,
            travelDistance,
            hitRadius);
    }
}
