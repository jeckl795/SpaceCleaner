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
                prestigeUpgradeBaseCost);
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
