using SpaceCleaner.Core.Weapon;
using UnityEngine;

public abstract class WeaponDefinitionSO : ScriptableObject
{
    [Header("Display")]
    [SerializeField] private string displayName = "Weapon";
    [SerializeField] private Sprite displayIcon;
    [SerializeField, TextArea] private string description;
    [SerializeField] private string awakeningName;
    [SerializeField, TextArea] private string awakeningDescription;

    [Header("Base Settings")]
    [SerializeField] private float delay = 1f;
    [SerializeField, Min(1)] private long baseUpgradeCost = 25;
    [SerializeField, Min(0.01f)] private float damageCoefficient = 1f;

    [Header("Effect")]
    [SerializeField] private WeaponEffect weaponEffectPrefab;

    public string WeaponId => WeaponIds.GetId(DefinitionType);
    public WeaponEffect WeaponEffectPrefab => weaponEffectPrefab;
    public Sprite DisplayIcon => displayIcon;
    public string DisplayName => displayName;
    public string Description => description;
    public string AwakeningName => awakeningName;
    public string AwakeningDescription => awakeningDescription;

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
