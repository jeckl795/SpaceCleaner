using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Player;
using TMPro;
using UnityEngine;

public enum PlayerInfoValue
{
    Currency,
    PrestigeToken
}

public sealed class PlayerInfoViewer : MonoBehaviour
{
    [SerializeField] private PlayerInfoValue infoValue = PlayerInfoValue.Currency;

    private TextMeshProUGUI valueText;
    private GameManager gameManager;
    private GameCore subscribedCore;
    private PlayerInstance subscribedPlayer;

    private void Awake()
    {
        switch (infoValue)
        {
            case PlayerInfoValue.Currency:
            case PlayerInfoValue.PrestigeToken:
                valueText = GetComponent<TextMeshProUGUI>();
                if (valueText == null)
                {
                    Debug.LogError("Player info display requires a TextMeshProUGUI component.", this);
                    enabled = false;
                }
                break;
            default:
                Debug.LogError("Unsupported player info value: " + infoValue, this);
                enabled = false;
                break;
        }
    }

    private void Start()
    {
        gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("GameManager instance not found.", this);
            enabled = false;
            return;
        }

        gameManager.CoreInitialized += OnCoreInitialized;
        if (gameManager.Core != null) OnCoreInitialized(gameManager.Core);
    }

    private void OnDestroy()
    {
        if (gameManager != null) gameManager.CoreInitialized -= OnCoreInitialized;
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (subscribedCore != null) subscribedCore.CurrencyChanged -= OnCurrencyChanged;
        if (subscribedPlayer != null) subscribedPlayer.PrestigeTokenChanged -= OnPrestigeTokenChanged;
        subscribedCore = null;
        subscribedPlayer = null;
    }

    private void OnCoreInitialized(GameCore core)
    {
        Unsubscribe();
        subscribedCore = core;

        switch (infoValue)
        {
            case PlayerInfoValue.Currency:
                subscribedCore.CurrencyChanged += OnCurrencyChanged;
                RefreshValue(subscribedCore.PlayerSystem.PlayerInstance.Currency);
                break;
            case PlayerInfoValue.PrestigeToken:
                subscribedPlayer = subscribedCore.PlayerSystem.PlayerInstance;
                subscribedPlayer.PrestigeTokenChanged += OnPrestigeTokenChanged;
                RefreshValue(subscribedPlayer.PrestigeToken);
                break;
            default:
                Debug.LogError("Unsupported player info value: " + infoValue, this);
                enabled = false;
                break;
        }
    }

    private void OnCurrencyChanged(CurrencyChangedEventArgs args)
    {
        RefreshValue(args.CurrentBalance);
    }

    private void OnPrestigeTokenChanged(PlayerInstance player)
    {
        RefreshValue(player.PrestigeToken);
    }

    private void RefreshValue(long value)
    {
        valueText.text = value.ToStringKMB();
    }
}
