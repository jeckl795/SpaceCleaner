using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using TMPro;
using UnityEngine;

public enum LevelInfoValue
{
    Level,
    MeteorCount
}

public sealed class LevelInfoViewer : MonoBehaviour
{
    [SerializeField] private LevelInfoValue infoValue;

    private TextMeshProUGUI infoText;
    private GameManager gameManager;
    private GameCore subscribedCore;

    private void Awake()
    {
        infoText = GetComponent<TextMeshProUGUI>();
        if (infoText == null)
        {
            Debug.LogError("Level info display requires a TextMeshProUGUI component.", this);
            enabled = false;
            return;
        }

        if (infoValue != LevelInfoValue.Level && infoValue != LevelInfoValue.MeteorCount)
        {
            Debug.LogError("Unsupported level info value: " + infoValue, this);
            enabled = false;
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
        UnsubscribeFromCore();
    }

    private void OnCoreInitialized(GameCore core)
    {
        UnsubscribeFromCore();
        subscribedCore = core;
        subscribedCore.LevelChanged += OnLevelChanged;

        if (infoValue == LevelInfoValue.MeteorCount)
        {
            subscribedCore.MeteorDestroyed += OnMeteorDestroyed;
            RefreshMeteorCount();
        }
        else
        {
            RefreshLevel(subscribedCore.LevelSystem.CurrentLevel);
        }
    }

    private void OnLevelChanged(LevelChangedEventArgs args)
    {
        if (infoValue == LevelInfoValue.Level)
        {
            RefreshLevel(args.LevelNumber);
        }
        else
        {
            RefreshMeteorCount();
        }
    }

    private void OnMeteorDestroyed(MeteorDestroyedEventArgs args)
    {
        RefreshMeteorCount();
    }

    private void RefreshLevel(long level)
    {
        infoText.text = "제 " + level + " 은하";
    }

    private void RefreshMeteorCount()
    {
        int meteorCount = subscribedCore.MeteorSystem.MeteorCount;
        int destroyedMeteorCount = meteorCount - subscribedCore.MeteorSystem.RemainingMeteorCount;
        infoText.text = destroyedMeteorCount.ToStringKMB() + "/" + meteorCount.ToStringKMB();
    }

    private void UnsubscribeFromCore()
    {
        if (subscribedCore == null) return;

        subscribedCore.LevelChanged -= OnLevelChanged;
        subscribedCore.MeteorDestroyed -= OnMeteorDestroyed;
        subscribedCore = null;
    }
}
