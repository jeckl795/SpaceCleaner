using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Level;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject gravityFieldPrefab;
    [SerializeField] private GameObject meteorPrefab;
    [SerializeField] private GameObject playerShipPrefab;
    [SerializeField] private LevelDefinitionSO levelDefinition;
    [SerializeField] private PlayerDefinitionSO playerDefinition;
    [Header("Weapon Selection")]
    [SerializeField] private SelectWeaponPanel selectWeaponPanel;
    [Header("Mini Map")]
    [SerializeField] private MiniMapGraphic miniMapGraphic;
    [Header("Weapon Slots")]
    [SerializeField] private Transform weaponSlotContainer;
    [SerializeField] private WeaponSlotItem weaponSlotPrefab;
    [Header("Currency Reward Effect")]
    [SerializeField] private RectTransform currencyEffectContainer;
    [SerializeField] private CurrencyRewardEffect currencyRewardEffectPrefab;
    [Header("Camera Follow")]
    [SerializeField] private Vector2 cameraOffset = new Vector2(0f, 1f);
    [SerializeField, Min(0f)] private float cameraFollowSmoothTime = 0.2f;

    public GameCore Core { get; private set; }
    public event Action<GameCore> CoreInitialized;

    public Sprite GetWeaponIcon(WeaponType weaponType)
    {
        WeaponDefinitionSO definition = GetWeaponDefinition(weaponType);
        if (definition == null) return null;

        if (definition.DisplayIcon == null)
        {
            Debug.LogError("No icon assigned for weapon '" + definition.WeaponId + "'.", definition);
        }
        return definition.DisplayIcon;
    }

    public WeaponDefinitionSO GetWeaponDefinition(WeaponType weaponType)
    {
        if (levelDefinition == null)
        {
            Debug.LogError("Cannot find a weapon definition without a level definition.", this);
            return null;
        }

        string weaponId = WeaponIds.GetId(weaponType);
        WeaponDefinitionSO[] weaponDefinitions = levelDefinition.WeaponDefinitions;
        for (int i = 0; i < weaponDefinitions.Length; i++)
        {
            WeaponDefinitionSO definition = weaponDefinitions[i];
            if (definition.WeaponId == weaponId) return definition;
        }

        Debug.LogError("No weapon definition found for id '" + weaponId + "'.", levelDefinition);
        return null;
    }

    private Camera mainCamera;
    private Transform playerShipTransform;
    private PlayerShipComponent playerShip;
    private Vector3 cameraFollowVelocity;
    private readonly List<GameObject> meteorObjects = new List<GameObject>();
    private readonly List<WeaponSlotItem> weaponSlotItems = new List<WeaponSlotItem>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("A GameManager already exists in this scene.", this);
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogWarning("Main camera not found.", this);
        }

        if (gravityFieldPrefab == null || meteorPrefab == null || playerShipPrefab == null)
        {
            Debug.LogError("Set the prefabs.", this);
            enabled = false;
            return;
        }

        if (levelDefinition == null)
        {
            Debug.LogError("Assign a level definition.", this);
            enabled = false;
            return;
        }

        if (playerDefinition == null)
        {
            Debug.LogError("Assign a player definition.", this);
            enabled = false;
            return;
        }

        if (meteorPrefab.GetComponent<MeteorComponent>() == null)
        {
            Debug.LogError("Meteor prefab needs MeteorComponent.", this);
            enabled = false;
            return;
        }

        if (playerShipPrefab.GetComponent<PlayerShipComponent>() == null)
        {
            Debug.LogError("Player ship prefab needs PlayerShipComponent.", this);
            enabled = false;
            return;
        }

        LevelData levelData;
        string levelError;
        if (!levelDefinition.TryCreateLevelData(out levelData, out levelError))
        {
            Debug.LogError("Invalid level definition: " + levelError, levelDefinition);
            enabled = false;
            return;
        }

        PlayerData playerData;
        string playerError;
        if (!playerDefinition.TryCreatePlayerData(out playerData, out playerError))
        {
            Debug.LogError("Invalid player definition: " + playerError, playerDefinition);
            enabled = false;
            return;
        }

        Core = new GameCore(levelData, playerData);
        if (selectWeaponPanel == null)
        {
            Debug.LogError("Assign the SelectWeaponPanel in the Inspector.", this);
        }
        else
        {
            selectWeaponPanel.Initialize(Core, this);
        }

        if (currencyEffectContainer == null || currencyRewardEffectPrefab == null)
        {
            Debug.LogError("Assign the currency effect container and prefab.", this);
        }

        WeaponEffectPresenter effectPresenter = GetComponent<WeaponEffectPresenter>();
        if (effectPresenter == null) effectPresenter = gameObject.AddComponent<WeaponEffectPresenter>();
        effectPresenter.Initialize(Core, levelDefinition.WeaponDefinitions);
        InitializeWeaponSlotItems();

        Instantiate(gravityFieldPrefab, ToVector3(levelData.GravityFieldPosition), Quaternion.identity, transform);

        Core.LevelChanged += OnLevelChanged;
        Core.MeteorDestroyed += OnMeteorDestroyed;
        Core.PrestigeCompleted += OnPrestigeCompleted;
        CreateMeteorViews();

        GameObject playerShipObject = Instantiate(
            playerShipPrefab,
            ToVector3(Core.PlayerSystem.PlayerInstance.Position),
            Quaternion.identity,
            transform);
        playerShip = playerShipObject.GetComponent<PlayerShipComponent>();
        playerShip.Instance = Core.PlayerSystem.PlayerInstance;
        playerShip.System = Core.PlayerSystem;
        playerShipTransform = playerShip.transform;
        if (mainCamera != null)
        {
            cameraFollowVelocity = Vector3.zero;
            mainCamera.transform.position = GetCameraTargetPosition();
        }
        if (miniMapGraphic == null)
        {
            Debug.LogError("Assign the mini map graphic in the Inspector.", this);
        }
        else
        {
            miniMapGraphic.Initialize(Core);
        }
        CoreInitialized?.Invoke(Core);
    }

    private void Update() => Core?.Loop(Time.deltaTime);

    private void OnDestroy()
    {
        if (Core != null) Core.LevelChanged -= OnLevelChanged;
        if (Core != null) Core.MeteorDestroyed -= OnMeteorDestroyed;
        if (Core != null) Core.PrestigeCompleted -= OnPrestigeCompleted;
        if (Core != null) Core.WeaponSystem.SlotChanged -= OnWeaponSlotChanged;
        if (selectWeaponPanel != null) selectWeaponPanel.Deinitialize();
        ClearWeaponSlotItems();
        if (Instance == this) Instance = null;
    }

    private void InitializeWeaponSlotItems()
    {
        if (weaponSlotContainer == null || weaponSlotPrefab == null)
        {
            Debug.LogError("Assign the weapon slot container and prefab.", this);
            return;
        }

        Core.WeaponSystem.SlotChanged += OnWeaponSlotChanged;
        RefreshWeaponSlotItems();
    }

    private void OnWeaponSlotChanged(WeaponSlot slot) => RefreshWeaponSlotItems();

    private void RefreshWeaponSlotItems()
    {
        if (Core == null || weaponSlotContainer == null || weaponSlotPrefab == null) return;

        var weaponSystem = Core.WeaponSystem;
        var slots = weaponSystem.Slots;
        int openSlotCount = 0;
        while (openSlotCount < slots.Count && slots[openSlotCount].Weapon != null)
        {
            openSlotCount++;
        }

        int desiredCount = Mathf.Min(slots.Count, Mathf.Min(weaponSystem.MaxSlotCount, openSlotCount) + 1);
        while (weaponSlotItems.Count > desiredCount)
        {
            int lastIndex = weaponSlotItems.Count - 1;
            var item = weaponSlotItems[lastIndex];
            weaponSlotItems.RemoveAt(lastIndex);
            if(item != null) Destroy(item.gameObject);
        }

        while (weaponSlotItems.Count < desiredCount)
        {
            int slotNumber = weaponSlotItems.Count + 1;
            var item = Instantiate(weaponSlotPrefab, weaponSlotContainer);
            item.SetSlotNumber(slotNumber);
            weaponSlotItems.Add(item);
        }
    }

    private void ClearWeaponSlotItems()
    {
        foreach(var item in weaponSlotItems)
        {
            if(item != null) Destroy(item.gameObject);
        }

        weaponSlotItems.Clear();
    }

    private void OnLevelChanged(LevelChangedEventArgs args)
    {
        ClearMeteorViews();
        CreateMeteorViews();
    }

    private void OnPrestigeCompleted()
    {
        if (playerShip == null) return;

        playerShip.ResetPosition();
        if (mainCamera == null) return;

        cameraFollowVelocity = Vector3.zero;
        mainCamera.transform.position = GetCameraTargetPosition();
    }

    private void OnMeteorDestroyed(MeteorDestroyedEventArgs args)
    {
        if (mainCamera == null || currencyEffectContainer == null ||
            currencyRewardEffectPrefab == null)
        {
            return;
        }

        Vector3 screenPosition = mainCamera.WorldToScreenPoint(ToVector3(args.Position));
        if (screenPosition.z <= 0f) return;

        Canvas canvas = currencyEffectContainer.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        Vector2 effectPosition;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                currencyEffectContainer,
                screenPosition,
                eventCamera,
                out effectPosition))
        {
            return;
        }

        CurrencyRewardEffect effect = Instantiate(currencyRewardEffectPrefab, currencyEffectContainer);
        effect.Play(args.CurrencyReward, effectPosition);
    }

    private void CreateMeteorViews()
    {
        for (int i = 0; i < Core.MeteorSystem.MeteorCount; i++)
        {
            MeteorInstance meteor = Core.MeteorSystem.GetMeteor(i);
            GameObject meteorObject = Instantiate(
                meteorPrefab,
                ToVector3(meteor.Position),
                Quaternion.identity,
                transform);
            meteorObject.GetComponent<MeteorComponent>().Instance = meteor;
            meteorObjects.Add(meteorObject);
        }
    }

    private void ClearMeteorViews()
    {
        for (int i = 0; i < meteorObjects.Count; i++)
        {
            GameObject meteorObject = meteorObjects[i];
            if (meteorObject == null) continue;

            meteorObject.SetActive(false);
            Destroy(meteorObject);
        }

        meteorObjects.Clear();
    }

    private void LateUpdate()
    {
        if (Core == null || mainCamera == null || playerShipTransform == null) return;

        Vector3 cameraPosition = mainCamera.transform.position;
        mainCamera.transform.position = Vector3.SmoothDamp(
            cameraPosition,
            GetCameraTargetPosition(),
            ref cameraFollowVelocity,
            cameraFollowSmoothTime);
    }

    private Vector3 GetCameraTargetPosition()
    {
        Vector3 cameraPosition = mainCamera.transform.position;
        Vector3 playerPosition = playerShipTransform.position;
        return new Vector3(
            playerPosition.x + cameraOffset.x,
            playerPosition.y + cameraOffset.y,
            cameraPosition.z);
    }

    private static Vector3 ToVector3(Position2D position) => new Vector3(position.X, position.Y, 0f);
}