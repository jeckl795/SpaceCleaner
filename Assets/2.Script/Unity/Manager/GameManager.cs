using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Map;
using SpaceCleaner.Core.Level;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject gravityFieldPrefab;
    [SerializeField] private GameObject meteorPrefab;
    [SerializeField] private GameObject playerShipPrefab;
    [SerializeField] private LevelDefinitionSO levelDefinition;
    [Header("Camera Follow")]
    [SerializeField] private Vector2 cameraOffset = new Vector2(0f, 1f);
    [SerializeField, Min(0f)] private float cameraFollowSmoothTime = 0.2f;

    public GameCore Core { get; private set; }
    public event Action<GameCore> CoreInitialized;

    private Camera mainCamera;
    private Transform playerShipTransform;
    private Vector3 cameraFollowVelocity;
    private readonly List<GameObject> meteorObjects = new List<GameObject>();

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

        Core = new GameCore(levelData);
        WeaponEffectPresenter effectPresenter = GetComponent<WeaponEffectPresenter>();
        if (effectPresenter == null) effectPresenter = gameObject.AddComponent<WeaponEffectPresenter>();
        effectPresenter.Initialize(Core, levelDefinition.WeaponDefinitions);

        Instantiate(gravityFieldPrefab, ToVector3(levelData.GravityFieldPosition), Quaternion.identity, transform);

        Core.LevelChanged += OnLevelChanged;
        CreateMeteorViews();

        GameObject playerShipObject = Instantiate(
            playerShipPrefab,
            ToVector3(Core.PlayerSystem.PlayerInstance.Position),
            Quaternion.identity,
            transform);
        PlayerShipComponent playerShip = playerShipObject.GetComponent<PlayerShipComponent>();
        playerShip.Instance = Core.PlayerSystem.PlayerInstance;
        playerShip.System = Core.PlayerSystem;
        playerShipTransform = playerShip.transform;
        if (mainCamera != null)
        {
            cameraFollowVelocity = Vector3.zero;
            mainCamera.transform.position = GetCameraTargetPosition();
        }
        CoreInitialized?.Invoke(Core);
    }

    private void Update() => Core?.Loop(Time.deltaTime);

    private void OnDestroy()
    {
        if (Core != null) Core.LevelChanged -= OnLevelChanged;
        if (Instance == this) Instance = null;
    }

    private void OnLevelChanged(LevelChangedEventArgs args)
    {
        ClearMeteorViews();
        CreateMeteorViews();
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