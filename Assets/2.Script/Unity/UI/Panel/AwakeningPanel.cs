using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AwakeningPanel : BasePanel
{
    [SerializeField] private Button awakenButton;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Transform itemContainer;
    [SerializeField] private AwakeningItem itemPrefab;

    private readonly List<AwakeningItem> items = new List<AwakeningItem>();
    private readonly List<WeaponType> weaponTypes = new List<WeaponType>();
    private GameManager gameManager;
    private GameCore core;
    private PlayerInstance player;

    private void Awake() => awakenButton.onClick.AddListener(OnClickAwaken);

    private void OnEnable()
    {
        gameManager = GameManager.Instance;
        gameManager.CoreInitialized += OnCoreInitialized;
        awakenButton.interactable = false;
        if (gameManager.Core != null) OnCoreInitialized(gameManager.Core);
    }

    private void OnDisable()
    {
        gameManager.CoreInitialized -= OnCoreInitialized;
        Deinitialize();
    }

    private void OnCoreInitialized(GameCore gameCore)
    {
        Deinitialize();
        core = gameCore;
        player = core.PlayerSystem.PlayerInstance;
        player.PrestigeTokenChanged += OnPrestigeTokenChanged;
        core.WeaponSystem.WeaponAwakened += OnWeaponAwakened;

        weaponTypes.Clear();
        var seenTypes = new HashSet<WeaponType>();
        foreach (var weapon in core.Config.LevelData.WeaponDatas)
            if (seenTypes.Add(weapon.Type)) weaponTypes.Add(weapon.Type);

        while (items.Count < weaponTypes.Count)
            items.Add(Instantiate(itemPrefab, itemContainer));
        while (items.Count > weaponTypes.Count)
        {
            int index = items.Count - 1;
            items[index].gameObject.SetActive(false);
            Destroy(items[index].gameObject);
            items.RemoveAt(index);
        }

        Refresh();
    }

    private void Deinitialize()
    {
        if (player != null) player.PrestigeTokenChanged -= OnPrestigeTokenChanged;
        if (core != null) core.WeaponSystem.WeaponAwakened -= OnWeaponAwakened;
        player = null;
        core = null;
    }

    private void OnPrestigeTokenChanged(PlayerInstance changedPlayer) => RefreshButton();

    private void OnWeaponAwakened(WeaponType type) => Refresh();

    private void OnClickAwaken()
    {
        if (!gameManager.CanAcceptInput || player == null) return;
        player.TryAwakenWeapon(out _);
    }

    private void Refresh()
    {
        int index = 0;
        foreach (var type in weaponTypes)
        {
            if (core.WeaponSystem.IsAwakened(type))
                items[index++].SetWeapon(type);
        }
        while (index < items.Count)
            items[index++].SetWeapon(null);
        RefreshButton();
    }

    private void RefreshButton()
    {
        bool isComplete = core.WeaponSystem.AwakeningCandidateCount == 0;
        costText.text = isComplete ? "MAX" : PlayerInstance.WeaponAwakeningCost.ToStringKMB();
        awakenButton.interactable = !isComplete && player.PrestigeToken >= PlayerInstance.WeaponAwakeningCost;
    }
}
