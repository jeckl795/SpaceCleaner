using SpaceCleaner.Core.Weapon;
using SpaceCleaner.Core.Weapon.OrbitalBlade;
using UnityEngine;

[CreateAssetMenu(fileName = "OrbitalBladeWeapon", menuName = "Space Cleaner/Weapons/Orbital Blade")]
public sealed class OrbitalBladeWeaponDefinitionSO : WeaponDefinitionSO
{
    protected override WeaponType DefinitionType => WeaponType.OrbitalBlade;

    [Header("Orbit")]
    [SerializeField] private float orbitRadius = 1.25f;
    [SerializeField] private float orbitSpeed = 2.8f;
    [SerializeField] private float contactRadius = 0.45f;
    [SerializeField, Min(0.01f)] private float bladeDuration = 3f;
    [SerializeField, Min(0.01f)] private float damageInterval = 0.25f;
    [SerializeField] private int bladeCount = 3;

    public override IWeaponData ToWeaponData()
    {
        return new OrbitalBladeWeapon.WeaponData(
            CreateCommonData(),
            orbitRadius,
            orbitSpeed,
            contactRadius,
            bladeDuration,
            damageInterval,
            bladeCount);
    }
}
