using SpaceCleaner.Core.Weapon;
using UnityEngine;

public abstract class WeaponDefinitionSO : ScriptableObject
{
    [Header("Display")]
    [SerializeField] private string displayName = "Weapon";

    [Header("Base Settings")]
    [SerializeField] private float delay = 1f;
    [SerializeField, Min(1)] private long baseUpgradeCost = 25;
    [SerializeField, Min(0.01f)] private float damageCoefficient = 1f;

    [Header("Effect")]
    [SerializeField] private WeaponEffect weaponEffectPrefab;

    public string WeaponId => WeaponIds.GetId(DefinitionType);
    public WeaponEffect WeaponEffectPrefab => weaponEffectPrefab;

    protected abstract WeaponType DefinitionType { get; }

    public abstract IWeaponData ToWeaponData();

    protected WeaponCommonData CreateCommonData()
    {
        return new WeaponCommonData(
            DefinitionType,
            displayName,
            delay,
            baseUpgradeCost,
            damageCoefficient);
    }
}
