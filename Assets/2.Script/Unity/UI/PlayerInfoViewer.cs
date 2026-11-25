using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using TMPro;
using UnityEngine;

public enum PlayerInfoValue
{
    Currency
}

public sealed class PlayerInfoViewer : MonoBehaviour
{
    [SerializeField] private PlayerInfoValue infoValue = PlayerInfoValue.Currency;

    private TextMeshProUGUI currencyText;
    private GameManager gameManager;
    private GameCore subscribedCore;

    private void Awake()
    {
        switch (infoValue)
        {
            case PlayerInfoValue.Currency:
                currencyText = GetComponent<TextMeshProUGUI>();
                if (currencyText == null)
                {
                    Debug.LogError("Currency display requires a TextMeshProUGUI component.", this);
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
        if (subscribedCore != null) subscribedCore.CurrencyChanged -= OnCurrencyChanged;
    }

    private void OnCoreInitialized(GameCore core)
    {
        if (subscribedCore != null) subscribedCore.CurrencyChanged -= OnCurrencyChanged;
        subscribedCore = core;

        switch (infoValue)
        {
            case PlayerInfoValue.Currency:
                subscribedCore.CurrencyChanged += OnCurrencyChanged;
                RefreshCurrency(subscribedCore.PlayerSystem.PlayerInstance.Currency);
                break;
            default:
                Debug.LogError("Unsupported player info value: " + infoValue, this);
                enabled = false;
                break;
        }
    }

    private void OnCurrencyChanged(CurrencyChangedEventArgs args)
    {
        RefreshCurrency(args.CurrentBalance);
    }

    private void RefreshCurrency(long currency)
    {
        currencyText.text = currency.ToStringKMB();
    }
}
