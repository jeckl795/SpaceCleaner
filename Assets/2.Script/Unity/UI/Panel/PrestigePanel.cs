using System;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PrestigePanel : BasePanel
{
    [SerializeField] private Button prestigeButton;
    [SerializeField] private GameObject levelBlock;
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text rewardText;
    [SerializeField] private Button moveSpeedButton;
    [SerializeField] private TMP_Text moveSpeedCostText;
    [SerializeField] private TMP_Text moveSpeedLevelText;
    [SerializeField] private TMP_Text moveSpeedValueText;
    [SerializeField] private Button gravityButton;
    [SerializeField] private TMP_Text gravityCostText;
    [SerializeField] private TMP_Text gravityLevelText;
    [SerializeField] private TMP_Text gravityValueText;
    [SerializeField] private Button weaponSlotButton;
    [SerializeField] private TMP_Text weaponSlotCostText;
    [SerializeField] private TMP_Text weaponSlotLevelText;
    [SerializeField] private TMP_Text weaponSlotValueText;

    private GameCore core;
    private GameManager gameManager;
    private PlayerInstance player;

    public void Initialize(GameCore gameCore, GameManager manager)
    {
        if (gameCore == null || manager == null)
        {
            Debug.LogError("GameCore and GameManager are required to initialize PrestigePanel.", this);
            return;
        }

        Deinitialize();

        core = gameCore;
        gameManager = manager;
        player = core.PlayerSystem.PlayerInstance;
        core.LevelChanged += OnLevelChanged;
        core.PrestigeCompleted += Refresh;
        core.CurrencyChanged += OnCurrencyChanged;
        player.PrestigeTokenChanged += OnPrestigeTokenChanged;
        Refresh();
    }

    public void Deinitialize()
    {
        if (core != null)
        {
            core.LevelChanged -= OnLevelChanged;
            core.PrestigeCompleted -= Refresh;
            core.CurrencyChanged -= OnCurrencyChanged;
        }
        if (player != null) player.PrestigeTokenChanged -= OnPrestigeTokenChanged;

        core = null;
        gameManager = null;
        player = null;
    }

    private void Awake()
    {
        if (prestigeButton == null || levelBlock == null ||
            confirmPanel == null || confirmButton == null || rewardText == null ||
            moveSpeedButton == null || moveSpeedCostText == null ||
            moveSpeedLevelText == null || moveSpeedValueText == null ||
            gravityButton == null || gravityCostText == null ||
            gravityLevelText == null || gravityValueText == null ||
            weaponSlotButton == null || weaponSlotCostText == null ||
            weaponSlotLevelText == null || weaponSlotValueText == null)
        {
            Debug.LogError("Assign all PrestigePanel references in the Inspector.", this);
            enabled = false;
            return;
        }

        confirmButton.onClick.AddListener(OnClickPrestige);
        moveSpeedButton.onClick.AddListener(OnClickMoveSpeedUpgrade);
        gravityButton.onClick.AddListener(OnClickGravityUpgrade);
        weaponSlotButton.onClick.AddListener(OnClickWeaponSlotUpgrade);
    }

    private void OnEnable()
    {
        confirmPanel.SetActive(false);
        Refresh();
    }

    private void OnDestroy()
    {
        Deinitialize();
        if (confirmButton != null) confirmButton.onClick.RemoveListener(OnClickPrestige);
        if (moveSpeedButton != null) moveSpeedButton.onClick.RemoveListener(OnClickMoveSpeedUpgrade);
        if (gravityButton != null) gravityButton.onClick.RemoveListener(OnClickGravityUpgrade);
        if (weaponSlotButton != null) weaponSlotButton.onClick.RemoveListener(OnClickWeaponSlotUpgrade);
    }

    private void OnLevelChanged(LevelChangedEventArgs args) => Refresh();

    private void OnCurrencyChanged(CurrencyChangedEventArgs args) => Refresh();

    private void OnPrestigeTokenChanged(PlayerInstance changedPlayer) => Refresh();

    private void OnClickPrestige()
    {
        if (gameManager == null || !gameManager.CanAcceptInput || core == null) return;
        if (!core.TryPrestige()) return;

        Close();
    }

    private void OnClickMoveSpeedUpgrade() => Upgrade(() => player.TryUpgradeMoveSpeed());

    private void OnClickGravityUpgrade() => Upgrade(() => player.TryUpgradeGravity());

    private void OnClickWeaponSlotUpgrade() => Upgrade(() => player.TryUpgradeWeaponSlot());

    private void Upgrade(Func<bool> tryUpgrade)
    {
        if (gameManager == null || !gameManager.CanAcceptInput || player == null) return;

        tryUpgrade();
        Refresh();
    }

    private void Refresh()
    {
        if (!enabled || core == null || player == null) return;

        bool isLevelReached = core.IsPrestigeLevelReached;
        levelBlock.SetActive(!isLevelReached);
        prestigeButton.interactable = isLevelReached;
        rewardText.text = core.GetPrestigeReward().ToStringKMB();

        PlayerData data = player.Data;
        int moveSpeedCount = player.MoveSpeedUpgradeCount;
        int gravityCount = player.GravityUpgradeCount;
        RefreshItem(
            moveSpeedButton,
            moveSpeedCostText,
            moveSpeedLevelText,
            moveSpeedValueText,
            moveSpeedCount,
            PlayerInstance.MaxPrestigeUpgradeCount,
            player.GetMoveSpeedUpgradeCost(),
            FormatPercent(data.MoveSpeedCoefficient * moveSpeedCount),
            FormatPercent(data.MoveSpeedCoefficient * (moveSpeedCount + 1)));
        RefreshItem(
            gravityButton,
            gravityCostText,
            gravityLevelText,
            gravityValueText,
            gravityCount,
            PlayerInstance.MaxPrestigeUpgradeCount,
            player.GetGravityUpgradeCost(),
            FormatPercent(player.GravityReduction),
            FormatPercent(Math.Min(0.9f, data.GravityCoefficient * (gravityCount + 1))));
        int weaponSlotCount = player.WeaponSlotUpgradeCount;
        int maxSlotCount = core.WeaponSystem.MaxSlotCount;
        RefreshItem(
            weaponSlotButton,
            weaponSlotCostText,
            weaponSlotLevelText,
            weaponSlotValueText,
            weaponSlotCount,
            player.MaxWeaponSlotUpgradeCount,
            player.GetWeaponSlotUpgradeCost(),
            maxSlotCount.ToString(),
            (maxSlotCount + 1).ToString());
    }

    private void RefreshItem(
        Button button,
        TMP_Text costText,
        TMP_Text levelText,
        TMP_Text valueText,
        int upgradeCount,
        int maxUpgradeCount,
        long cost,
        string current,
        string next)
    {
        bool isMax = upgradeCount >= maxUpgradeCount;
        levelText.text = isMax ? "Lv. MAX" : "Lv. " + (upgradeCount + 1);
        valueText.text = isMax ? current : current + "->" + next;
        costText.text = isMax ? "MAX" : cost.ToStringKMB();
        button.interactable = !isMax && player.PrestigeToken >= cost;
    }

    private static string FormatPercent(double ratio) => Math.Round(ratio * 100d) + "%";
}
