using SpaceCleaner.Core.Level;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Weapon;
using UnityEngine;

[CreateAssetMenu(fileName = "LevelDefinition", menuName = "Space Cleaner/Level")]
public sealed class LevelDefinitionSO : ScriptableObject
{
    [Header("Gravity Field")]
    [SerializeField] private Vector2 gravityFieldPosition;

    [Header("Meteor Field")]
    [SerializeField, Min(1)] private int meteorCount = 500;
    [SerializeField, Min(0f)] private float minOrbitRadius = 5f;
    [SerializeField, Min(0f)] private float maxOrbitRadius = 15f;
    [SerializeField] private float minAngularSpeed = 0.03f;
    [SerializeField] private float maxAngularSpeed = 0.08f;
    [SerializeField] private int randomSeed;
    [SerializeField, Min(1)] private int meteorMaxHealth = 10;
    [SerializeField, Min(0)] private long meteorCurrencyReward = 1;

    [Header("Infinite Progression")]
    [SerializeField, Min(0f)] private float meteorCountGrowthRate = 0.01f;
    [SerializeField, Min(1)] private int maxMeteorCount = 1000;
    [SerializeField, Min(0.01f)] private float healthCoefficient = 1f;
    [SerializeField, Min(1f)] private float currencyRewardGrowthRate = 1.2f;

    [Header("Weapons")]
    [SerializeField] private WeaponDefinitionSO[] weaponDefinitions;

    public WeaponDefinitionSO[] WeaponDefinitions => weaponDefinitions;

    public bool TryCreateLevelData(out LevelData levelData, out string error)
    {
        levelData = null;
        error = null;

        if (!IsFinite(gravityFieldPosition.x) || !IsFinite(gravityFieldPosition.y))
        {
            error = "Gravity field position must contain finite values.";
            return false;
        }

        if (meteorCount <= 0)
        {
            error = "Meteor count must be greater than zero.";
            return false;
        }

        if (!IsFinite(minOrbitRadius) || !IsFinite(maxOrbitRadius) ||
            minOrbitRadius < 0f || maxOrbitRadius < minOrbitRadius)
        {
            error = "Orbit radius values must be finite, non-negative, and ordered.";
            return false;
        }

        if (!IsFinite(minAngularSpeed) || !IsFinite(maxAngularSpeed) ||
            maxAngularSpeed < minAngularSpeed)
        {
            error = "Angular speed values must be finite and ordered.";
            return false;
        }

        if (meteorMaxHealth <= 0 || meteorCurrencyReward < 0)
        {
            error = "Meteor health must be positive and currency reward cannot be negative.";
            return false;
        }

        if (!IsFinite(meteorCountGrowthRate) || meteorCountGrowthRate < 0f ||
            maxMeteorCount < meteorCount ||
            !IsFinite(healthCoefficient) || healthCoefficient <= 0f ||
            !IsFinite(currencyRewardGrowthRate) || currencyRewardGrowthRate < 1f)
        {
            error = "Level progression settings must be finite, non-decreasing, and within their configured limits.";
            return false;
        }

        if (weaponDefinitions == null || weaponDefinitions.Length == 0)
        {
            error = "Assign at least one weapon definition.";
            return false;
        }

        var weaponDatas = new IWeaponData[weaponDefinitions.Length];
        for (int i = 0; i < weaponDefinitions.Length; i++)
        {
            if (weaponDefinitions[i] == null)
            {
                error = "Weapon definition at index " + i + " is missing.";
                return false;
            }

            weaponDatas[i] = weaponDefinitions[i].ToWeaponData();
        }

        var settings = new MeteorGenerationSettings(
            meteorCount,
            minOrbitRadius,
            maxOrbitRadius,
            minAngularSpeed,
            maxAngularSpeed,
            randomSeed,
            meteorMaxHealth,
            meteorCurrencyReward);
        var progressionSettings = new LevelProgressionSettings(
            meteorCountGrowthRate,
            maxMeteorCount,
            healthCoefficient,
            currencyRewardGrowthRate);
        levelData = LevelData.CreateGenerated(
            new SpaceCleaner.Core.Position2D(gravityFieldPosition.x, gravityFieldPosition.y),
            settings,
            weaponDatas,
            progressionSettings,
            1L);
        return true;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
