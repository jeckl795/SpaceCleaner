using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WeaponSlotItem : MonoBehaviour
{
    private int slotNumber;
    [Header("Lock")]
    [SerializeField] private GameObject lockedContainer;
    [SerializeField] private TMP_Text unlockCostText;
    [SerializeField] private Button unlockButton;

    [Header("Unlock")]
    [SerializeField] private GameObject unlockedContainer;
    [SerializeField] private WeaponIcon weaponIcon;
    [SerializeField] private TMP_Text weaponNameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text upgradeCostText;
    [SerializeField] private Slider powerUpProgressSlider;
    [SerializeField] private List<Toggle> powerUpToggles = new List<Toggle>();
    [SerializeField] private Button upgradeButton;

    [Header("LimitedSlot")]
    [SerializeField] private GameObject limitedSlotContainer;

    private GameManager gameManager;
    private GameCore core;
    private WeaponSlot slot;
    private BaseWeapon weapon;
    private bool initialized;

    private void Start()
    {
        if (lockedContainer == null || unlockedContainer == null || limitedSlotContainer == null ||
            weaponIcon == null || weaponNameText == null || levelText == null ||
            damageText == null || upgradeCostText == null || unlockCostText == null ||
            powerUpProgressSlider == null || upgradeButton == null ||
            unlockButton == null || powerUpToggles == null ||
            powerUpToggles.Count != 5 || slotNumber < 1)
        {
            Debug.LogError("Assign all WeaponSlotItem references in the Inspector.", this);
            enabled = false;
            return;
        }

        foreach (var toggle in powerUpToggles)
        {
            if (toggle != null) continue;

            Debug.LogError("All five power-up toggles must be assigned.", this);
            enabled = false;
            return;
        }

        gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("GameManager instance not found.", this);
            enabled = false;
            return;
        }

        powerUpProgressSlider.wholeNumbers = false;
        upgradeButton.onClick.AddListener(OnClickUpgrade);
        unlockButton.onClick.AddListener(OnClickUnlock);
        initialized = true;
        Subscribe();
    }

    private void OnEnable()
    {
        if (initialized) Subscribe();
    }

    private void Subscribe()
    {
        gameManager.CoreInitialized += OnCoreInitialized;
        if (gameManager.Core != null) OnCoreInitialized(gameManager.Core);
    }

    public void SetSlotNumber(int number)
    {
        if (number < 1)
        {
            Debug.LogError("Weapon slot number must be positive.", this);
            return;
        }

        slotNumber = number;
        if (core != null) OnCoreInitialized(core);
    }

    private void OnDisable()
    {
        if (gameManager != null) gameManager.CoreInitialized -= OnCoreInitialized;
        if (core != null)
        {
            core.CurrencyChanged -= OnCurrencyChanged;
            core.WeaponSystem.SlotChanged -= OnSlotChanged;
        }
        if (weapon != null) weapon.Upgraded -= OnWeaponUpgraded;
        core = null;
        slot = null;
        weapon = null;
        if (weaponIcon != null) weaponIcon.SetWeapon(null);
    }

    private void OnDestroy()
    {
        if (upgradeButton != null) upgradeButton.onClick.RemoveListener(OnClickUpgrade);
        if (unlockButton != null) unlockButton.onClick.RemoveListener(OnClickUnlock);
    }

    private void OnCoreInitialized(GameCore gameCore)
    {
        if (core != null)
        {
            core.CurrencyChanged -= OnCurrencyChanged;
            core.WeaponSystem.SlotChanged -= OnSlotChanged;
        }
        if (weapon != null) weapon.Upgraded -= OnWeaponUpgraded;

        core = gameCore;
        if (slotNumber > core.WeaponSystem.Slots.Count)
        {
            Debug.LogError("WeaponSystem does not contain slot " + slotNumber + ".", this);
            enabled = false;
            return;
        }

        slot = core.WeaponSystem.Slots[slotNumber - 1];
        core.CurrencyChanged += OnCurrencyChanged;
        core.WeaponSystem.SlotChanged += OnSlotChanged;
        Refresh();
    }

    private void OnCurrencyChanged(CurrencyChangedEventArgs args) => Refresh();

    private void OnSlotChanged(WeaponSlot changedSlot)
    {
        Refresh();
    }

    private void OnWeaponUpgraded(BaseWeapon upgradedWeapon)
    {
        if (weapon == upgradedWeapon) Refresh();
    }

    private void OnClickUpgrade()
    {
        if (gameManager == null || !gameManager.CanAcceptInput || core == null || slot?.Weapon == null) return;

        core.WeaponSystem.UpgradeWeapon(slot.Weapon.Definition.Type);
        Refresh();
    }

    private void OnClickUnlock()
    {
        if (gameManager == null || !gameManager.CanAcceptInput || core == null || slot == null || slot.IsUnlocked ||
            slotNumber > core.WeaponSystem.MaxSlotCount ||
            !IsNextSlotToUnlock())
        {
            return;
        }

        if (!core.WeaponSystem.OpenSlot())
        {
            Debug.LogWarning("Unable to open the next weapon slot.", this);
        }
    }

    private bool IsNextSlotToUnlock()
    {
        if (core == null || core.WeaponSystem.PendingSelectRequest != null) return false;

        foreach (var weaponSlot in core.WeaponSystem.Slots)
        {
            if (!weaponSlot.IsUnlocked) return weaponSlot.SlotNumber == slotNumber;
        }

        return false;
    }

    private void Refresh()
    {
        if (core == null || slot == null) return;

        bool isLimited = slotNumber > core.WeaponSystem.MaxSlotCount;
        bool isUnlocked = slot.IsUnlocked && slot.Weapon != null;
        limitedSlotContainer.SetActive(isLimited);
        lockedContainer.SetActive(!isLimited && !isUnlocked);
        unlockedContainer.SetActive(!isLimited && isUnlocked);
        unlockCostText.text = slot.UnlockCost.ToStringKMB();
        unlockButton.interactable = !isLimited && !slot.IsUnlocked && IsNextSlotToUnlock() &&
            core.PlayerSystem.PlayerInstance.Currency >= slot.UnlockCost;

        if (weapon != slot.Weapon)
        {
            if (weapon != null) weapon.Upgraded -= OnWeaponUpgraded;
            weapon = slot.Weapon;
            weaponIcon.SetWeapon(weapon == null ? (WeaponType?)null : weapon.Definition.Type);
            if (weapon != null) weapon.Upgraded += OnWeaponUpgraded;
        }

        if (weapon == null)
        {
            ClearWeaponInfo();
            return;
        }

        int upgradeLevel = weapon.UpgradeLevel;
        int powerUpLevel = BaseWeapon.GetPowerUpLevel(upgradeLevel);
        int damage = core.WeaponSystem.GetWeaponDamage(weapon.Definition.Type);
        long upgradeCost = core.WeaponSystem.GetUpgradeCost(weapon.Definition.Type);
        upgradeButton.interactable =
            core.PlayerSystem.PlayerInstance.Currency >= upgradeCost;

        weaponNameText.text = weapon.Definition.Common.DisplayName;
        levelText.text = "Lv. " + weapon.UpgradeLevel;
        damageText.text = "데미지:" + damage.ToStringKMB();
        upgradeCostText.text = upgradeCost.ToStringKMB();

        int previousPowerUpLevel;
        int nextPowerUpLevel;
        GetPowerUpRange(upgradeLevel, out previousPowerUpLevel, out nextPowerUpLevel);
        powerUpProgressSlider.minValue = previousPowerUpLevel;
        powerUpProgressSlider.maxValue = nextPowerUpLevel;
        powerUpProgressSlider.SetValueWithoutNotify(
            Mathf.Clamp(upgradeLevel, previousPowerUpLevel, nextPowerUpLevel));

        for (int i = 0; i < powerUpToggles.Count; i++)
        {
            powerUpToggles[i].SetIsOnWithoutNotify(i < powerUpLevel);
        }

    }

    private void ClearWeaponInfo()
    {
        upgradeButton.interactable = false;
        weaponIcon.SetWeapon(null);
        weaponNameText.text = "";
        levelText.text = "";
        damageText.text = "";
        upgradeCostText.text = "";
        powerUpProgressSlider.minValue = 0f;
        powerUpProgressSlider.maxValue = 10f;
        powerUpProgressSlider.SetValueWithoutNotify(0f);

        foreach (var toggle in powerUpToggles) toggle.SetIsOnWithoutNotify(false);
    }

    private static void GetPowerUpRange(
        int weaponLevel,
        out int previousPowerUpLevel,
        out int nextPowerUpLevel)
    {
        if (weaponLevel < 10)
        {
            previousPowerUpLevel = 0;
            nextPowerUpLevel = 10;
        }
        else if (weaponLevel < 25)
        {
            previousPowerUpLevel = 10;
            nextPowerUpLevel = 25;
        }
        else if (weaponLevel < 50)
        {
            previousPowerUpLevel = 25;
            nextPowerUpLevel = 50;
        }
        else if (weaponLevel < 75)
        {
            previousPowerUpLevel = 50;
            nextPowerUpLevel = 75;
        }
        else
        {
            previousPowerUpLevel = 75;
            nextPowerUpLevel = 100;
        }
    }
}
