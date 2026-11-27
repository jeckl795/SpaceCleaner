using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Level;
using SpaceCleaner.Core.Player;
using SpaceCleaner.Core.Weapon;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    private const string saveKey = "SpaceCleaner.GameSave";
    private const float saveInterval = 30f;
    private const double maxOfflineSeconds = 8d * 60d * 60d;
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject gravityFieldPrefab;
    [SerializeField] private GameObject meteorPrefab;
    [SerializeField] private GameObject playerShipPrefab;
    [SerializeField] private LevelDefinitionSO levelDefinition;
    [SerializeField] private PlayerDefinitionSO playerDefinition;
    [Header("Game Core")]
    [SerializeField, Range(0.01f, 100f)] private float orbitSmoothingLevel = 1f;
    [Header("Weapon Selection")]
    [SerializeField] private SelectWeaponPanel selectWeaponPanel;
    [SerializeField] private PrestigePanel prestigePanel;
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
    public bool CanAcceptInput => presentationReady && !isPaused && !isCalculating;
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
    private Transform meteorContainer;
    private Transform playerShipTransform;
    private PlayerShipComponent playerShip;
    private WeaponEffectPresenter effectPresenter;
    private string pausedSnapshot;
    private CancellationTokenSource offlineCancellation;
    private int offlineGeneration;
    private bool isCalculating;
    private bool isPaused;
    private bool presentationReady;
    private bool saveRequested;
    private float saveTimer;
    private Vector3 cameraFollowVelocity;
    private readonly HashSet<MeteorComponent> meteorObjects = new HashSet<MeteorComponent>();
    private readonly List<WeaponSlotItem> weaponSlotItems = new List<WeaponSlotItem>();
    private readonly HashSet<CurrencyRewardEffect> currencyEffects = new HashSet<CurrencyRewardEffect>();
    private ObjectPool<MeteorComponent> meteorPool;
    private ObjectPool<CurrencyRewardEffect> currencyEffectPool;
    private ObjectPool<WeaponSlotItem> weaponSlotPool;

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

        var configuration = new GameCore.Configuration(levelData, playerData, orbitSmoothingLevel);
        if (PlayerPrefs.HasKey(saveKey))
        {
            try
            {
                pausedSnapshot = PlayerPrefs.GetString(saveKey);
                DateTimeOffset savedAt;
                Core = GameCore.CreateSimulator(configuration, pausedSnapshot, out savedAt);
            }
            catch (Exception exception) when (exception is JsonException || exception is ArgumentException ||
                exception is InvalidOperationException || exception is OverflowException || exception is PlayerPrefsException)
            {
                Debug.LogError("Unable to load saved game: " + exception.Message, this);
                enabled = false;
                return;
            }

            BeginOfflineCalculation();
            return;
        }

        try
        {
            Core = new GameCore(configuration);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            Debug.LogError("Invalid game core option: " + exception.Message, this);
            enabled = false;
            return;
        }
        InitializeCorePresentation();
        SaveProgress(DateTimeOffset.UtcNow);
    }

    private void InitializeCorePresentation()
    {
        InitializePools();
        if (selectWeaponPanel == null)
        {
            Debug.LogError("Assign the SelectWeaponPanel in the Inspector.", this);
        }
        else
        {
            selectWeaponPanel.Initialize(Core, this);
        }

        if (prestigePanel == null)
        {
            Debug.LogError("Assign the PrestigePanel in the Inspector.", this);
        }
        else
        {
            prestigePanel.Initialize(Core, this);
        }

        if (currencyEffectContainer == null || currencyRewardEffectPrefab == null)
        {
            Debug.LogError("Assign the currency effect container and prefab.", this);
        }

        effectPresenter = GetComponent<WeaponEffectPresenter>();
        if (effectPresenter == null) effectPresenter = gameObject.AddComponent<WeaponEffectPresenter>();
        effectPresenter.Initialize(Core, levelDefinition.WeaponDefinitions);
        InitializeWeaponSlotItems();

        Instantiate(gravityFieldPrefab, ToVector3(Core.Config.LevelData.GravityFieldPosition), Quaternion.identity, transform);

        Core.LevelChanged += OnLevelChanged;
        Core.MeteorDestroyed += OnMeteorDestroyed;
        Core.PrestigeCompleted += OnPrestigeCompleted;
        Core.CurrencyChanged += OnCurrencyChanged;
        Core.PlayerSystem.PlayerInstance.PrestigeUpgraded += OnPrestigeUpgraded;
        CreateMeteorViews();

        GameObject playerShipObject = Instantiate(
            playerShipPrefab,
            ToVector3(Core.PlayerSystem.PlayerInstance.Position),
            Quaternion.identity,
            transform);
        playerShip = playerShipObject.GetComponent<PlayerShipComponent>();
        playerShip.Instance = Core.PlayerSystem.PlayerInstance;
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
        Core.WeaponSystem.PresentRuntime();
        presentationReady = true;
        CoreInitialized?.Invoke(Core);
    }

    private void Update()
    {
        if (Core == null || !presentationReady || isPaused || isCalculating) return;
        Core.Loop(Time.deltaTime * GetDebugSpeedMultiplier());
        saveTimer += Time.unscaledDeltaTime;
        if (saveRequested || saveTimer >= saveInterval) SaveProgress(DateTimeOffset.UtcNow);
    }

    private static float GetDebugSpeedMultiplier()
    {
#if UNITY_EDITOR || DEBUG
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.tabKey.isPressed) return 10f;
#endif
        return 1f;
    }

    private void OnDestroy()
    {
        CancelOfflineCalculation();
        if (Core != null) Core.LevelChanged -= OnLevelChanged;
        if (Core != null) Core.MeteorDestroyed -= OnMeteorDestroyed;
        if (Core != null) Core.PrestigeCompleted -= OnPrestigeCompleted;
        if (Core != null) Core.CurrencyChanged -= OnCurrencyChanged;
        if (Core != null) Core.PlayerSystem.PlayerInstance.PrestigeUpgraded -= OnPrestigeUpgraded;
        if (Core != null) Core.WeaponSystem.SlotChanged -= OnWeaponSlotChanged;
        if (selectWeaponPanel != null) selectWeaponPanel.Deinitialize();
        if (prestigePanel != null) prestigePanel.Deinitialize();
        ClearMeteorViews();
        ClearWeaponSlotItems();
        if (currencyEffectPool != null)
        {
            foreach (var effect in currencyEffects)
                if (effect != null) Destroy(effect.gameObject);
            foreach (var effect in currencyEffectPool.pool)
                if (effect != null) Destroy(effect.gameObject);
            currencyEffects.Clear();
            currencyEffectPool.pool.Clear();
        }
        if (weaponSlotPool != null)
        {
            foreach (var item in weaponSlotPool.pool)
                if (item != null) Destroy(item.gameObject);
            weaponSlotPool.pool.Clear();
        }
        if (Instance == this) Instance = null;
    }

    private void OnApplicationPause(bool paused)
    {
        if (isPaused == paused) return;
        isPaused = paused;
        if (paused)
        {
            if (isCalculating)
            {
                CancelOfflineCalculation();
                return;
            }
            if (Core == null || !presentationReady) return;
            try
            {
                pausedSnapshot = Core.CreateSaveJson(DateTimeOffset.UtcNow);
                TrySaveJson(pausedSnapshot);
            }
            catch (Exception exception) when (exception is JsonException || exception is ArgumentException ||
                exception is InvalidOperationException)
            {
                Debug.LogError("Unable to capture game state before suspension: " + exception.Message, this);
                pausedSnapshot = null;
            }
            return;
        }

        if (Core != null && pausedSnapshot != null) BeginOfflineCalculation();
    }

    private void OnApplicationQuit()
    {
        if (Core != null && presentationReady && !isPaused && !isCalculating)
            SaveProgress(DateTimeOffset.UtcNow);
    }

    private void CancelOfflineCalculation()
    {
        offlineGeneration++;
        CancellationTokenSource cancellation = offlineCancellation;
        offlineCancellation = null;
        if (cancellation != null) cancellation.Cancel();
    }

    private async void BeginOfflineCalculation()
    {
        if (Core == null || pausedSnapshot == null || isPaused) return;
        CancelOfflineCalculation();
        int generation = offlineGeneration;
        var cancellation = new CancellationTokenSource();
        offlineCancellation = cancellation;
        isCalculating = true;
        string snapshot = pausedSnapshot;
        GameCore.Configuration configuration = Core.Config;
        try
        {
            OfflineCalculation calculation = await Task.Run(
                () => CalculateOffline(configuration, snapshot, cancellation.Token),
                cancellation.Token);
            if (this == null || isPaused || generation != offlineGeneration) return;
            if (calculation.ClockMovedBack)
                Debug.LogWarning("Saved game time is in the future; offline elapsed time was set to zero.", this);
            if (!TrySaveJson(calculation.Core.CreateSaveJson(calculation.SavedAtUtc)))
            {
                enabled = false;
                return;
            }

            GameCore previous = Core;
            Core = calculation.Core;
            pausedSnapshot = null;
            if (presentationReady) ReplaceCorePresentation(previous);
            else InitializeCorePresentation();
            saveTimer = 0f;
            saveRequested = false;
            if (calculation.Result.CurrencyReward > 0 && currencyEffectContainer != null && currencyRewardEffectPrefab != null)
            {
                CurrencyRewardEffect effect = GetCurrencyEffect();
                effect.Play(calculation.Result.CurrencyReward, Vector2.zero);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception) when (exception is JsonException || exception is ArgumentException ||
            exception is InvalidOperationException || exception is OverflowException)
        {
            if (this != null && generation == offlineGeneration)
            {
                Debug.LogError("Unable to calculate offline progress: " + exception.Message, this);
                enabled = false;
            }
        }
        finally
        {
            cancellation.Dispose();
            if (generation == offlineGeneration)
            {
                offlineCancellation = null;
                isCalculating = false;
            }
        }
    }

    private static OfflineCalculation CalculateOffline(
        GameCore.Configuration configuration, string snapshot, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DateTimeOffset savedAt;
        GameCore core = GameCore.CreateSimulator(configuration, snapshot, out savedAt);
        DateTimeOffset startedAt = DateTimeOffset.UtcNow;
        double elapsed = (startedAt - savedAt).TotalSeconds;
        bool clockMovedBack = elapsed < 0d;
        OfflineRewardResult result = core.Simulate(Math.Max(0d, elapsed), cancellationToken);
        core = result.Core;
        DateTimeOffset completedAt = DateTimeOffset.UtcNow;
        double calculationTime = (completedAt - startedAt).TotalSeconds;
        if (calculationTime > 0d && result.ElapsedSeconds < maxOfflineSeconds)
        {
            double extraTime = Math.Min(calculationTime, maxOfflineSeconds - result.ElapsedSeconds);
            OfflineRewardResult extra = core.RunSimulation(extraTime, cancellationToken);
            result.ElapsedSeconds += extra.ElapsedSeconds;
            result.CurrencyReward = AddSaturated(result.CurrencyReward, extra.CurrencyReward);
            result.DestroyedMeteorCount = AddSaturated(result.DestroyedMeteorCount, extra.DestroyedMeteorCount);
            result.EndLevel = extra.EndLevel;
        }
        cancellationToken.ThrowIfCancellationRequested();
        return new OfflineCalculation(core, result, completedAt, clockMovedBack);
    }

    private static long AddSaturated(long first, long second) =>
        first > long.MaxValue - second ? long.MaxValue : first + second;

    private sealed class OfflineCalculation
    {
        public GameCore Core { get; }
        public OfflineRewardResult Result { get; }
        public DateTimeOffset SavedAtUtc { get; }
        public bool ClockMovedBack { get; }

        public OfflineCalculation(GameCore core, OfflineRewardResult result, DateTimeOffset savedAtUtc, bool clockMovedBack)
        {
            Core = core;
            Result = result;
            SavedAtUtc = savedAtUtc;
            ClockMovedBack = clockMovedBack;
        }
    }

    private void ReplaceCorePresentation(GameCore previous)
    {
        previous.LevelChanged -= OnLevelChanged;
        previous.MeteorDestroyed -= OnMeteorDestroyed;
        previous.PrestigeCompleted -= OnPrestigeCompleted;
        previous.CurrencyChanged -= OnCurrencyChanged;
        previous.PlayerSystem.PlayerInstance.PrestigeUpgraded -= OnPrestigeUpgraded;
        previous.WeaponSystem.SlotChanged -= OnWeaponSlotChanged;
        if (selectWeaponPanel != null) selectWeaponPanel.Initialize(Core, this);
        if (prestigePanel != null) prestigePanel.Initialize(Core, this);
        if (effectPresenter != null) effectPresenter.Initialize(Core, levelDefinition.WeaponDefinitions);
        Core.LevelChanged += OnLevelChanged;
        Core.MeteorDestroyed += OnMeteorDestroyed;
        Core.PrestigeCompleted += OnPrestigeCompleted;
        Core.CurrencyChanged += OnCurrencyChanged;
        Core.PlayerSystem.PlayerInstance.PrestigeUpgraded += OnPrestigeUpgraded;
        Core.WeaponSystem.SlotChanged += OnWeaponSlotChanged;
        ClearMeteorViews();
        CreateMeteorViews();
        playerShip.Instance = Core.PlayerSystem.PlayerInstance;
        OnPrestigeCompleted();
        if (miniMapGraphic != null) miniMapGraphic.Initialize(Core);
        RefreshWeaponSlotItems();
        Core.WeaponSystem.PresentRuntime();
        CoreInitialized?.Invoke(Core);
    }

    private void SaveProgress(DateTimeOffset utcNow)
    {
        saveTimer = 0f;
        saveRequested = false;
        try { TrySaveJson(Core.CreateSaveJson(utcNow)); }
        catch (Exception exception) when (exception is JsonException || exception is ArgumentException ||
            exception is InvalidOperationException)
        {
            Debug.LogError("Unable to save game: " + exception.Message, this);
        }
    }

    private bool TrySaveJson(string json)
    {
        try
        {
            PlayerPrefs.SetString(saveKey, json);
            PlayerPrefs.Save();
            return true;
        }
        catch (PlayerPrefsException exception)
        {
            Debug.LogError("Unable to write game save: " + exception.Message, this);
            return false;
        }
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

    private void OnWeaponSlotChanged(WeaponSlot slot)
    {
        saveRequested = true;
        RefreshWeaponSlotItems();
    }

    private void OnCurrencyChanged(CurrencyChangedEventArgs args)
    {
        if (args.CurrentBalance < args.PreviousBalance) saveRequested = true;
    }

    private void OnPrestigeUpgraded(PlayerInstance player) => saveRequested = true;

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
            if(item != null) weaponSlotPool.Release(item);
        }

        while (weaponSlotItems.Count < desiredCount)
        {
            int slotNumber = weaponSlotItems.Count + 1;
            var item = weaponSlotPool.Get();
            item.SetSlotNumber(slotNumber);
            item.transform.SetAsLastSibling();
            weaponSlotItems.Add(item);
        }
    }

    private void ClearWeaponSlotItems()
    {
        foreach(var item in weaponSlotItems)
        {
            if(item != null) weaponSlotPool.Release(item);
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
        saveRequested = true;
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

        CurrencyRewardEffect effect = GetCurrencyEffect();
        effect.Play(args.CurrencyReward, effectPosition);
    }

    private void CreateMeteorViews()
    {
        for (int i = 0; i < Core.MeteorSystem.Meteors.Count; i++)
        {
            MeteorInstance meteor = Core.MeteorSystem.Meteors[i];
            var meteorObject = meteorPool.Get();
            meteorObjects.Add(meteorObject);
            meteorObject.Instance = meteor;
        }
    }

    private void ClearMeteorViews()
    {
        foreach (var meteor in meteorObjects)
        {
            if (meteor == null) continue;
            meteor.Instance = null;
            meteorPool.Release(meteor);
        }

        meteorObjects.Clear();
    }

    private void InitializePools()
    {
        if (meteorPool != null) return;

        meteorContainer = new GameObject("Meteors").transform;
        meteorContainer.SetParent(transform, false);
        meteorPool = new ObjectPool<MeteorComponent>();
        meteorPool.creator = () =>
        {
            var meteor = Instantiate(meteorPrefab, meteorContainer).GetComponent<MeteorComponent>();
            meteor.Initialize(ReleaseMeteor);
            return meteor;
        };
        meteorPool.activator = meteor => meteor.gameObject.SetActive(true);
        meteorPool.disactivator = meteor => meteor.gameObject.SetActive(false);

        weaponSlotPool = new ObjectPool<WeaponSlotItem>();
        weaponSlotPool.creator = () => Instantiate(weaponSlotPrefab, weaponSlotContainer);
        weaponSlotPool.activator = item => item.gameObject.SetActive(true);
        weaponSlotPool.disactivator = item => item.gameObject.SetActive(false);

        currencyEffectPool = new ObjectPool<CurrencyRewardEffect>();
        currencyEffectPool.creator = () =>
        {
            var effect = Instantiate(currencyRewardEffectPrefab, currencyEffectContainer);
            effect.Initialize(ReleaseCurrencyEffect);
            return effect;
        };
        currencyEffectPool.activator = effect => effect.gameObject.SetActive(true);
        currencyEffectPool.disactivator = effect => effect.gameObject.SetActive(false);
    }

    private void ReleaseMeteor(MeteorComponent meteor)
    {
        if (!meteorObjects.Remove(meteor)) return;
        meteor.Instance = null;
        meteorPool.Release(meteor);
    }

    private CurrencyRewardEffect GetCurrencyEffect()
    {
        var effect = currencyEffectPool.Get();
        currencyEffects.Add(effect);
        effect.transform.SetAsLastSibling();
        return effect;
    }

    private void ReleaseCurrencyEffect(CurrencyRewardEffect effect)
    {
        if (!currencyEffects.Remove(effect)) return;
        currencyEffectPool.Release(effect);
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