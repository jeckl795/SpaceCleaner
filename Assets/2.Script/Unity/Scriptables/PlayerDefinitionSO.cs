using System;
using SpaceCleaner.Core.Player;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerDefinition", menuName = "Space Cleaner/Player")]
public sealed class PlayerDefinitionSO : ScriptableObject
{
    [SerializeField, Min(0f)] private float startOffset = 2f;
    [SerializeField, Min(0)] private long initialCurrency;
    [SerializeField, Min(0f)] private float moveSpeed = 5f;
    [SerializeField, Min(0f)] private float moveSpeedCoefficient = 0.3f;
    [SerializeField, Min(0f)] private float gravityCoefficient = 0.08f;
    [SerializeField, Min(1)] private long prestigeUpgradeBaseCost = 10;
    [SerializeField, Min(1)] private long weaponSlotUpgradeBaseCost = 100;
    [SerializeField, Min(1f)] private double weaponSlotUpgradeCostMultiplier = 2d;

    public bool TryCreatePlayerData(out PlayerData playerData, out string error)
    {
        try
        {
            playerData = new PlayerData(
                startOffset,
                moveSpeed,
                initialCurrency,
                moveSpeedCoefficient,
                gravityCoefficient,
                prestigeUpgradeBaseCost,
                weaponSlotUpgradeBaseCost,
                weaponSlotUpgradeCostMultiplier);
            error = null;
            return true;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            playerData = null;
            error = exception.Message;
            return false;
        }
    }
}
